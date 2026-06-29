using TccPrototype.Domain.Entities;

namespace TccPrototype.Application.Abstractions;

public interface IFileRepository
{
    Task AddAsync(FileVersion fileVersion, CancellationToken cancellationToken = default);

    Task<FileVersion?> GetAsync(Guid fileId, int version, CancellationToken cancellationToken = default);

    Task<FileVersion?> GetLatestAsync(Guid fileId, CancellationToken cancellationToken = default);

    Task<List<FileVersion>> ListVersionsAsync(Guid fileId, CancellationToken cancellationToken = default);

    Task<int> GetNextVersionAsync(Guid fileId, CancellationToken cancellationToken = default);
}
