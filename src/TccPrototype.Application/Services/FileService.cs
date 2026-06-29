using TccPrototype.Application;
using TccPrototype.Application.Abstractions;
using TccPrototype.Domain.Entities;
using TccPrototype.Domain.Events;

namespace TccPrototype.Application.Services;

public sealed class FileService : IFileService
{
    private readonly IContentHashService _contentHashService;
    private readonly IEventPublisher _eventPublisher;
    private readonly IFileRepository _fileRepository;

    public FileService(
        IContentHashService contentHashService,
        IEventPublisher eventPublisher,
        IFileRepository fileRepository)
    {
        _contentHashService = contentHashService;
        _eventPublisher = eventPublisher;
        _fileRepository = fileRepository;
    }

    public async Task<FileInsertResult> InsertAsync(FileUpload file, CancellationToken cancellationToken = default)
    {
        var fileId = Guid.NewGuid();
        var version = 1;
        var createdAt = DateTimeOffset.UtcNow;
        var hashes = _contentHashService.Compute(file.Content);

        var entity = new FileVersion
        {
            FileId = fileId,
            Version = version,
            FileName = file.FileName,
            ContentType = file.ContentType,
            Checksum = hashes.Checksum,
            HashedFile = hashes.HashedFile,
            Content = file.Content,
            CreatedAt = createdAt
        };

        await _fileRepository.AddAsync(entity, cancellationToken);

        await _eventPublisher.PublishAsync(
            new FileCreatedEvent(
                fileId,
                file.FileName,
                version,
                hashes.Checksum,
                hashes.HashedFile,
                file.ContentType,
                file.Content,
                createdAt),
            cancellationToken);

        return new FileInsertResult(
            fileId,
            version,
            file.FileName,
            file.ContentType,
            hashes.Checksum,
            hashes.HashedFile,
            $"/files/{fileId}/versions/{version}/content");
    }

    public async Task<FileVersionResult?> GetLatestAsync(Guid fileId, CancellationToken cancellationToken = default)
    {
        var entity = await _fileRepository.GetLatestAsync(fileId, cancellationToken);
        return entity is null
            ? null
            : new FileVersionResult(
                entity.FileId,
                entity.Version,
                entity.FileName,
                entity.ContentType,
                entity.Checksum,
                entity.HashedFile,
                entity.CreatedAt);
    }

    public async Task<FileContentResult?> GetContentAsync(Guid fileId, int version, CancellationToken cancellationToken = default)
    {
        var entity = await _fileRepository.GetAsync(fileId, version, cancellationToken);
        return entity is null
            ? null
            : new FileContentResult(
                entity.FileId,
                entity.Version,
                entity.FileName,
                entity.ContentType,
                entity.Content);
    }
}
