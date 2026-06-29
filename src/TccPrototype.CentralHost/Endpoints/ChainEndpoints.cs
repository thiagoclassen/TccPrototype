using System.Security.Cryptography;
using MassTransit;
using TccPrototype.Application;
using TccPrototype.Application.Abstractions;
using TccPrototype.Domain.Events;

namespace TccPrototype.CentralHost.Endpoints;

public static class ChainEndpoints
{
    public static IEndpointRouteBuilder MapChainEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/").DisableAntiforgery();

        group.MapPost("/files", InsertFileAsync);
        group.MapPut("/files/{fileId:guid}", UpdateFileAsync);
        group.MapGet("/blocks/chain", GetChainAsync);
        group.MapGet("/blocks/chain/validate", ValidateChainAsync);
        group.MapGet("/blocks/current", GetCurrentBlockAsync);
        group.MapGet("/blocks/{blockNumber:int}", GetBlockAsync);
        group.MapGet("/internal/files/checksum-exists", ChecksumExistsAsync);
        group.MapGet("/internal/files/{fileId:guid}/latest", GetLatestFileAsync);
        group.MapGet("/files/{fileId:guid}", GetFileAsync);
        group.MapGet("/files/{fileId:guid}/history", GetFileHistoryAsync);
        group.MapGet("/files/{fileId:guid}/versions/{version:int}/content", DownloadFileAsync);
        group.MapPost("/blocks/seal", SealBlockAsync);

        return endpoints;
    }

    private static async Task<IResult> InsertFileAsync(
        IFormFile file,
        IBlockRepository blockRepository,
        IPublishEndpoint publishEndpoint,
        SemaphoreSlim mutationGate,
        CancellationToken cancellationToken)
    {
        await mutationGate.WaitAsync(cancellationToken);
        try
        {
            return await StoreFileAsync(
                fileId: null,
                file,
                blockRepository,
                publishEndpoint,
                cancellationToken);
        }
        finally
        {
            mutationGate.Release();
        }
    }

    private static async Task<IResult> UpdateFileAsync(
        Guid fileId,
        IFormFile file,
        IBlockRepository blockRepository,
        IPublishEndpoint publishEndpoint,
        SemaphoreSlim mutationGate,
        CancellationToken cancellationToken)
    {
        await mutationGate.WaitAsync(cancellationToken);
        try
        {
            return await StoreFileAsync(
                fileId,
                file,
                blockRepository,
                publishEndpoint,
                cancellationToken);
        }
        finally
        {
            mutationGate.Release();
        }
    }

    private static async Task<IResult> GetChainAsync(IBlockRepository blockRepository)
    {
        return Results.Ok(await blockRepository.GetChainAsync());
    }

    private static async Task<IResult> ValidateChainAsync(IBlockRepository blockRepository)
    {
        return Results.Ok(await blockRepository.ValidateChainAsync());
    }

    private static async Task<IResult> GetCurrentBlockAsync(IBlockRepository blockRepository)
    {
        return Results.Ok(await blockRepository.GetCurrentBlockAsync());
    }

    private static async Task<IResult> GetBlockAsync(int blockNumber, IBlockRepository blockRepository)
    {
        var block = await blockRepository.GetBlockAsync(blockNumber);
        return block is null ? Results.NotFound() : Results.Ok(block);
    }

    private static async Task<IResult> GetFileAsync(Guid fileId, IBlockRepository blockRepository)
    {
        var file = await blockRepository.FindLatestAsync(fileId);
        return file is null
            ? Results.NotFound()
            : Results.Ok(new
            {
                file.FileId,
                file.FileName,
                file.Version,
                file.Checksum,
                file.HashedFile,
                file.ContentType,
                file.CreatedAt
            });
    }

    private static async Task<IResult> GetFileHistoryAsync(Guid fileId, IBlockRepository blockRepository)
    {
        var history = await blockRepository.GetHistoryAsync(fileId);
        return history.Count == 0 ? Results.NotFound() : Results.Ok(history);
    }

    private static async Task<IResult> GetLatestFileAsync(Guid fileId, IBlockRepository blockRepository)
    {
        var version = await blockRepository.GetLatestVersionAsync(fileId);
        return version is null ? Results.NotFound() : Results.Ok(new { fileId, version });
    }

    private static async Task<IResult> ChecksumExistsAsync(string checksum, IBlockRepository blockRepository)
    {
        return Results.Ok(await blockRepository.ChecksumExistsAsync(checksum));
    }

    private static async Task<IResult> DownloadFileAsync(Guid fileId, int version, IBlockRepository blockRepository)
    {
        var file = await blockRepository.FindAsync(fileId, version);
        return file is null
            ? Results.NotFound()
            : Results.File(file.Content, file.ContentType, file.FileName);
    }

    private static async Task<IResult> SealBlockAsync(
        IBlockRepository blockRepository,
        IPublishEndpoint publishEndpoint,
        SemaphoreSlim mutationGate,
        CancellationToken cancellationToken)
    {
        await mutationGate.WaitAsync(cancellationToken);
        try
        {
            var sealedBlock = await blockRepository.SealCurrentBlockAsync(DateTimeOffset.UtcNow, cancellationToken);
            if (sealedBlock is null)
            {
                return Results.NoContent();
            }

            var sealedEvent = new BlockSealedEvent(
                sealedBlock.BlockNumber,
                sealedBlock.PreviousHash,
                sealedBlock.Hash,
                sealedBlock.SealedAt);

            await publishEndpoint.Publish(sealedEvent, cancellationToken);

            return Results.Ok(sealedEvent);
        }
        finally
        {
            mutationGate.Release();
        }
    }

    private static async Task<IResult> StoreFileAsync(
        Guid? fileId,
        IFormFile file,
        IBlockRepository blockRepository,
        IPublishEndpoint publishEndpoint,
        CancellationToken cancellationToken)
    {
        await using var memoryStream = new MemoryStream();
        await file.CopyToAsync(memoryStream, cancellationToken);

        var content = memoryStream.ToArray();
        var checksum = Convert.ToHexString(SHA256.HashData(content));
        var hashedFile = Convert.ToHexString(MD5.HashData(content));
        var contentType = file.ContentType ?? "application/octet-stream";
        var fileName = file.FileName;
        var createdAt = DateTimeOffset.UtcNow;

        if (fileId is null)
        {
            if (await blockRepository.ChecksumExistsAsync(checksum, cancellationToken))
            {
                return Results.Conflict(new { message = "A file with the same checksum already exists." });
            }

            var createdEvent = new FileCreatedEvent(
                Guid.NewGuid(),
                fileName,
                1,
                checksum,
                hashedFile,
                contentType,
                content,
                createdAt);

            await blockRepository.AppendAsync(createdEvent, cancellationToken);
            await publishEndpoint.Publish(createdEvent, cancellationToken);

            return Results.Created(
                $"/files/{createdEvent.FileId}/versions/{createdEvent.Version}/content",
                new FileInsertResult(
                    createdEvent.FileId,
                    createdEvent.Version,
                    createdEvent.FileName,
                    createdEvent.ContentType,
                    createdEvent.Checksum,
                    createdEvent.HashedFile,
                    $"/files/{createdEvent.FileId}/versions/{createdEvent.Version}/content"));
        }

        var latestVersion = await blockRepository.GetLatestVersionAsync(fileId.Value, cancellationToken);
        if (latestVersion is null)
        {
            return Results.NotFound();
        }

        var updatedEvent = new FileUpdatedEvent(
            fileId.Value,
            fileName,
            latestVersion.Value + 1,
            checksum,
            hashedFile,
            contentType,
            content,
            createdAt);

        await blockRepository.AppendAsync(updatedEvent, cancellationToken);
        await publishEndpoint.Publish(updatedEvent, cancellationToken);

        return Results.Created(
            $"/files/{updatedEvent.FileId}/versions/{updatedEvent.Version}/content",
            new FileInsertResult(
                updatedEvent.FileId,
                updatedEvent.Version,
                updatedEvent.FileName,
                updatedEvent.ContentType,
                updatedEvent.Checksum,
                updatedEvent.HashedFile,
                $"/files/{updatedEvent.FileId}/versions/{updatedEvent.Version}/content"));
    }
}
