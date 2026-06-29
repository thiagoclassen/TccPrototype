using Microsoft.EntityFrameworkCore;
using TccPrototype.Application.Abstractions;
using TccPrototype.Domain.Entities;
using TccPrototype.Infrastructure.Persistence;

namespace TccPrototype.Infrastructure.Repositories;

public sealed class FileRepository : IFileRepository
{
    private readonly BlockchainDbContext _dbContext;

    public FileRepository(BlockchainDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task AddAsync(FileVersion fileVersion, CancellationToken cancellationToken = default)
    {
        _dbContext.FileVersions.Add(fileVersion);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public Task<FileVersion?> GetAsync(Guid fileId, int version, CancellationToken cancellationToken = default)
    {
        return _dbContext.FileVersions
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.FileId == fileId && x.Version == version, cancellationToken);
    }

    public Task<FileVersion?> GetLatestAsync(Guid fileId, CancellationToken cancellationToken = default)
    {
        return _dbContext.FileVersions
            .AsNoTracking()
            .Where(x => x.FileId == fileId)
            .OrderByDescending(x => x.Version)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public Task<List<FileVersion>> ListVersionsAsync(Guid fileId, CancellationToken cancellationToken = default)
    {
        return _dbContext.FileVersions
            .AsNoTracking()
            .Where(x => x.FileId == fileId)
            .OrderBy(x => x.Version)
            .ToListAsync(cancellationToken);
    }

    public async Task<int> GetNextVersionAsync(Guid fileId, CancellationToken cancellationToken = default)
    {
        var latestVersion = await _dbContext.FileVersions
            .Where(x => x.FileId == fileId)
            .MaxAsync(x => (int?)x.Version, cancellationToken);

        return (latestVersion ?? 0) + 1;
    }
}
