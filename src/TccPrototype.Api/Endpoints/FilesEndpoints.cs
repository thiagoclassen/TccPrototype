using TccPrototype.Api.Services;

namespace TccPrototype.Api.Endpoints;

public static class FilesEndpoints
{
    public static IEndpointRouteBuilder MapFilesEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/files");

        group.MapPost("", InsertFileAsync).DisableAntiforgery();
        group.MapPut("/{fileId:guid}", UpdateFileAsync).DisableAntiforgery();
        group.MapGet("/{fileId:guid}", GetFileAsync);
        group.MapGet("/{fileId:guid}/history", GetHistoryAsync);
        group.MapGet("/{fileId:guid}/versions/{version:int}/content", DownloadFileAsync);

        return endpoints;
    }

    private static async Task<IResult> InsertFileAsync(
        IFormFile file,
        CentralNodeClient centralNodeClient,
        CancellationToken cancellationToken)
    {
        return await centralNodeClient.ForwardFileAsync(HttpMethod.Post, "/files", file, cancellationToken);
    }

    private static async Task<IResult> UpdateFileAsync(
        Guid fileId,
        IFormFile file,
        CentralNodeClient centralNodeClient,
        CancellationToken cancellationToken)
    {
        return await centralNodeClient.ForwardFileAsync(HttpMethod.Put, $"/files/{fileId}", file, cancellationToken);
    }

    private static async Task<IResult> GetFileAsync(
        Guid fileId,
        CentralNodeClient centralNodeClient,
        CancellationToken cancellationToken)
    {
        return await centralNodeClient.ProxyJsonAsync($"/files/{fileId}", cancellationToken);
    }

    private static async Task<IResult> GetHistoryAsync(
        Guid fileId,
        CentralNodeClient centralNodeClient,
        CancellationToken cancellationToken)
    {
        return await centralNodeClient.ProxyJsonAsync($"/files/{fileId}/history", cancellationToken);
    }

    private static async Task<IResult> DownloadFileAsync(
        Guid fileId,
        int version,
        CentralNodeClient centralNodeClient,
        CancellationToken cancellationToken)
    {
        return await centralNodeClient.ProxyFileAsync($"/files/{fileId}/versions/{version}/content", cancellationToken);
    }
}
