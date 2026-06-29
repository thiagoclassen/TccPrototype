using TccPrototype.Domain.Entities;
using TccPrototype.Domain.Events;
using TccPrototype.Application;

namespace TccPrototype.Application.Abstractions;

public interface IBlockRepository
{
    Task AppendAsync(IFileBlockEvent fileBlockEvent, CancellationToken cancellationToken = default);

    Task<OpenBlock> GetCurrentBlockAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<IBlockView>> GetChainAsync(CancellationToken cancellationToken = default);

    Task<IBlockView?> GetBlockAsync(int blockNumber, CancellationToken cancellationToken = default);

    Task<ChainValidationResult> ValidateChainAsync(CancellationToken cancellationToken = default);

    Task<SealedBlock?> SealCurrentBlockAsync(DateTimeOffset sealedAt, CancellationToken cancellationToken = default);

    Task<bool> ChecksumExistsAsync(string checksum, CancellationToken cancellationToken = default);

    Task<int?> GetLatestVersionAsync(Guid fileId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<FileHistoryEntryResult>> GetHistoryAsync(Guid fileId, CancellationToken cancellationToken = default);

    Task<BlockEntry?> FindAsync(Guid fileId, int version, CancellationToken cancellationToken = default);

    Task<BlockEntry?> FindLatestAsync(Guid fileId, CancellationToken cancellationToken = default);
}
