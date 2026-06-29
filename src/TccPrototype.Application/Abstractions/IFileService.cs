using TccPrototype.Application;

namespace TccPrototype.Application.Abstractions;

public interface IFileService
{
    Task<FileInsertResult> InsertAsync(FileUpload file, CancellationToken cancellationToken = default);

    Task<FileVersionResult?> GetLatestAsync(Guid fileId, CancellationToken cancellationToken = default);

    Task<FileContentResult?> GetContentAsync(Guid fileId, int version, CancellationToken cancellationToken = default);
}
