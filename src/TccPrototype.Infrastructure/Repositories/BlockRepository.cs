using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using TccPrototype.Application;
using TccPrototype.Application.Abstractions;
using TccPrototype.Domain.Entities;
using TccPrototype.Domain.Events;
using TccPrototype.Infrastructure.Persistence;
using TccPrototype.Infrastructure.Persistence.Entities;

namespace TccPrototype.Infrastructure.Repositories;

public sealed class BlockRepository : IBlockRepository
{
    private readonly BlockchainDbContext _dbContext;

    public BlockRepository(BlockchainDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task AppendAsync(IFileBlockEvent fileBlockEvent, CancellationToken cancellationToken = default)
    {
        await EnsureOpenBlockExistsAsync(cancellationToken);
        var openBlock = await _dbContext.OpenBlocks.SingleAsync(x => x.Id == 1, cancellationToken);

        _dbContext.OpenBlockEntries.Add(new OpenBlockEntryEntity
        {
            OpenBlockId = openBlock.Id,
            FileId = fileBlockEvent.FileId,
            FileName = fileBlockEvent.FileName,
            Version = fileBlockEvent.Version,
            Checksum = fileBlockEvent.Checksum,
            HashedFile = fileBlockEvent.HashedFile,
            ContentType = fileBlockEvent.ContentType,
            Content = fileBlockEvent.Content.ToArray(),
            CreatedAt = fileBlockEvent.CreatedAt
        });

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<OpenBlock> GetCurrentBlockAsync(CancellationToken cancellationToken = default)
    {
        await EnsureOpenBlockExistsAsync(cancellationToken);

        var openBlock = await _dbContext.OpenBlocks
            .AsNoTracking()
            .Include(x => x.Entries)
            .SingleAsync(x => x.Id == 1, cancellationToken);

        return MapOpenBlock(openBlock);
    }

    public async Task<IReadOnlyList<IBlockView>> GetChainAsync(CancellationToken cancellationToken = default)
    {
        var sealedBlocks = await _dbContext.SealedBlocks
            .AsNoTracking()
            .Include(x => x.Entries)
            .OrderBy(x => x.BlockNumber)
            .ToListAsync(cancellationToken);

        var currentBlock = await GetCurrentBlockAsync(cancellationToken);

        return sealedBlocks
            .Select(MapSealedBlock)
            .Cast<IBlockView>()
            .Concat(new IBlockView[] { currentBlock })
            .ToArray();
    }

    public async Task<IBlockView?> GetBlockAsync(int blockNumber, CancellationToken cancellationToken = default)
    {
        var sealedBlock = await _dbContext.SealedBlocks
            .AsNoTracking()
            .Include(x => x.Entries)
            .SingleOrDefaultAsync(x => x.BlockNumber == blockNumber, cancellationToken);

        if (sealedBlock is not null)
        {
            return MapSealedBlock(sealedBlock);
        }

        await EnsureOpenBlockExistsAsync(cancellationToken);
        var currentBlock = await _dbContext.OpenBlocks
            .AsNoTracking()
            .Include(x => x.Entries)
            .SingleAsync(x => x.Id == 1, cancellationToken);

        return currentBlock.BlockNumber == blockNumber ? MapOpenBlock(currentBlock) : null;
    }

    public async Task<ChainValidationResult> ValidateChainAsync(CancellationToken cancellationToken = default)
    {
        var sealedBlocks = await _dbContext.SealedBlocks
            .AsNoTracking()
            .Include(x => x.Entries)
            .OrderBy(x => x.BlockNumber)
            .ToListAsync(cancellationToken);

        if (sealedBlocks.Count == 0)
        {
            return new ChainValidationResult(Array.Empty<ChainValidationIssue>());
        }

        var blocks = sealedBlocks.Select(MapSealedBlock).ToArray();
        var issues = new List<ChainValidationIssue>();
        var blocksByHash = blocks.ToDictionary(block => block.Hash!, StringComparer.OrdinalIgnoreCase);
        var childrenByPreviousHash = blocks
            .GroupBy(block => block.PreviousHash, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.OrderBy(block => block.BlockNumber).ToArray(), StringComparer.OrdinalIgnoreCase);

        foreach (var block in blocks)
        {
            var expectedHash = ComputeBlockHash(
                block.BlockNumber,
                block.PreviousHash,
                block.Entries);

            if (!string.Equals(expectedHash, block.Hash, StringComparison.OrdinalIgnoreCase))
            {
                issues.Add(new ChainValidationIssue(
                    ChainValidationIssueType.HashMismatch,
                    block.BlockNumber,
                    block.Hash,
                    $"Block {block.BlockNumber} hash does not match its contents.",
                    Array.Empty<int>()));
            }
        }

        foreach (var block in blocks)
        {
            if (block.BlockNumber == blocks[0].BlockNumber)
            {
                if (!string.Equals(block.PreviousHash, "GENESIS", StringComparison.Ordinal))
                {
                    issues.Add(new ChainValidationIssue(
                        ChainValidationIssueType.BrokenLink,
                        block.BlockNumber,
                        block.Hash,
                        $"Block {block.BlockNumber} is not linked to the genesis block.",
                        Array.Empty<int>()));
                }

                continue;
            }

            var previousBlock = blocksByHash.Values
                .Where(candidate => candidate.BlockNumber < block.BlockNumber)
                .OrderByDescending(candidate => candidate.BlockNumber)
                .FirstOrDefault();

            if (previousBlock is null)
            {
                continue;
            }

            if (!string.Equals(block.PreviousHash, previousBlock.Hash, StringComparison.OrdinalIgnoreCase))
            {
                issues.Add(new ChainValidationIssue(
                    ChainValidationIssueType.BrokenLink,
                    block.BlockNumber,
                    block.Hash,
                    $"Block {block.BlockNumber} does not link to block {previousBlock.BlockNumber}.",
                    new[] { previousBlock.BlockNumber }));
            }

        }

        foreach (var (previousHash, children) in childrenByPreviousHash)
        {
            if (children.Length <= 1)
            {
                continue;
            }

            if (!blocksByHash.TryGetValue(previousHash, out var parentBlock))
            {
                continue;
            }

            issues.Add(new ChainValidationIssue(
                ChainValidationIssueType.BranchingLink,
                parentBlock.BlockNumber,
                parentBlock.Hash,
                $"Block {parentBlock.BlockNumber} has multiple sealed children.",
                children.Select(child => child.BlockNumber).ToArray()));

        }

        var reachableBlockNumbers = new HashSet<int> { blocks[0].BlockNumber };
        var currentBlock = blocks[0];

        while (childrenByPreviousHash.TryGetValue(currentBlock.Hash!, out var children) && children.Length > 0)
        {
            var canonicalChild = children[0];

            if (!string.Equals(canonicalChild.PreviousHash, currentBlock.Hash, StringComparison.OrdinalIgnoreCase) ||
                canonicalChild.BlockNumber != currentBlock.BlockNumber + 1)
            {
                break;
            }

            if (!reachableBlockNumbers.Add(canonicalChild.BlockNumber))
            {
                break;
            }

            currentBlock = canonicalChild;
        }

        foreach (var block in blocks)
        {
            if (reachableBlockNumbers.Contains(block.BlockNumber))
            {
                continue;
            }

            issues.Add(new ChainValidationIssue(
                ChainValidationIssueType.OrphanBlock,
                block.BlockNumber,
                block.Hash,
                $"Block {block.BlockNumber} is not linked to the main chain.",
                Array.Empty<int>()));
        }

        return new ChainValidationResult(issues);
    }

    public async Task<SealedBlock?> SealCurrentBlockAsync(DateTimeOffset sealedAt, CancellationToken cancellationToken = default)
    {
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

        await EnsureOpenBlockExistsAsync(cancellationToken);

        var openBlock = await _dbContext.OpenBlocks
            .Include(x => x.Entries)
            .SingleAsync(x => x.Id == 1, cancellationToken);

        if (!openBlock.Entries.Any())
        {
            return null;
        }

        var sealedBlockNumber = openBlock.BlockNumber;
        var previousHash = openBlock.PreviousHash;
        var createdAt = openBlock.CreatedAt;
        var sealedEntries = openBlock.Entries
            .OrderBy(x => x.Id)
            .Select(MapEntryToDomain)
            .ToArray();

        var blockHash = ComputeBlockHash(
            sealedBlockNumber,
            previousHash,
            sealedEntries);

        var sealedWriteLock = await _dbContext.SealedWriteLocks.SingleAsync(x => x.Id == 1, cancellationToken);
        sealedWriteLock.IsEnabled = true;
        await _dbContext.SaveChangesAsync(cancellationToken);

        _dbContext.SealedBlocks.Add(new SealedBlockEntity
        {
            BlockNumber = openBlock.BlockNumber,
            PreviousHash = openBlock.PreviousHash,
            BlockHash = blockHash,
            CreatedAt = openBlock.CreatedAt,
            SealedAt = sealedAt,
            Entries = openBlock.Entries
                .OrderBy(x => x.Id)
                .Select(x => new SealedBlockEntryEntity
                {
                    BlockNumber = openBlock.BlockNumber,
                    FileId = x.FileId,
                    FileName = x.FileName,
                    Version = x.Version,
                    Checksum = x.Checksum,
                    HashedFile = x.HashedFile,
                    ContentType = x.ContentType,
                    Content = x.Content.ToArray(),
                    CreatedAt = x.CreatedAt
                })
                .ToArray()
        });

        _dbContext.BlockIndex.AddRange(openBlock.Entries.Select(x => new BlockIndexEntity
        {
            FileId = x.FileId,
            Version = x.Version,
            BlockNumber = openBlock.BlockNumber
        }));

        openBlock.BlockNumber += 1;
        openBlock.PreviousHash = blockHash;
        openBlock.CreatedAt = sealedAt;
        _dbContext.OpenBlockEntries.RemoveRange(openBlock.Entries);

        await _dbContext.SaveChangesAsync(cancellationToken);

        sealedWriteLock.IsEnabled = false;
        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new SealedBlock(
            sealedBlockNumber,
            previousHash,
            blockHash,
            createdAt,
            sealedAt,
            sealedEntries);
    }

    public async Task<bool> ChecksumExistsAsync(string checksum, CancellationToken cancellationToken = default)
    {
        return await _dbContext.OpenBlockEntries
            .AsNoTracking()
            .AnyAsync(x => x.Checksum == checksum, cancellationToken)
            || await _dbContext.SealedBlockEntries
                .AsNoTracking()
                .AnyAsync(x => x.Checksum == checksum, cancellationToken);
    }

    public async Task<int?> GetLatestVersionAsync(Guid fileId, CancellationToken cancellationToken = default)
    {
        var latest = await FindLatestAsync(fileId, cancellationToken);
        return latest?.Version;
    }

    public async Task<IReadOnlyList<FileHistoryEntryResult>> GetHistoryAsync(Guid fileId, CancellationToken cancellationToken = default)
    {
        var blocks = await GetChainAsync(cancellationToken);

        return blocks
            .SelectMany(block => block.Entries
                .Where(entry => entry.FileId == fileId)
                .Select(entry => new FileHistoryEntryResult(
                    entry.FileId,
                    entry.FileName,
                    entry.Version,
                    entry.Checksum,
                    entry.HashedFile,
                    entry.ContentType,
                    entry.CreatedAt,
                    block.BlockNumber,
                    $"/files/{entry.FileId}/versions/{entry.Version}/content")))
            .OrderBy(entry => entry.Version)
            .ToArray();
    }

    public async Task<BlockEntry?> FindAsync(Guid fileId, int version, CancellationToken cancellationToken = default)
    {
        var openEntry = await _dbContext.OpenBlockEntries
            .AsNoTracking()
            .Where(x => x.FileId == fileId && x.Version == version)
            .SingleOrDefaultAsync(cancellationToken);

        if (openEntry is not null)
        {
            return MapEntry(openEntry);
        }

        var index = await _dbContext.BlockIndex
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.FileId == fileId && x.Version == version, cancellationToken);

        if (index is null)
        {
            return null;
        }

        var sealedEntry = await _dbContext.SealedBlockEntries
            .AsNoTracking()
            .SingleOrDefaultAsync(x =>
                x.BlockNumber == index.BlockNumber &&
                x.FileId == fileId &&
                x.Version == version,
                cancellationToken);

        return sealedEntry is null ? null : MapEntry(sealedEntry);
    }

    public async Task<BlockEntry?> FindLatestAsync(Guid fileId, CancellationToken cancellationToken = default)
    {
        var openEntry = await _dbContext.OpenBlockEntries
            .AsNoTracking()
            .Where(x => x.FileId == fileId)
            .OrderByDescending(x => x.Version)
            .FirstOrDefaultAsync(cancellationToken);

        if (openEntry is not null)
        {
            return MapEntry(openEntry);
        }

        var index = await _dbContext.BlockIndex
            .AsNoTracking()
            .Where(x => x.FileId == fileId)
            .OrderByDescending(x => x.Version)
            .FirstOrDefaultAsync(cancellationToken);

        if (index is null)
        {
            return null;
        }

        var sealedEntry = await _dbContext.SealedBlockEntries
            .AsNoTracking()
            .SingleOrDefaultAsync(x =>
                x.BlockNumber == index.BlockNumber &&
                x.FileId == fileId &&
                x.Version == index.Version,
                cancellationToken);

        return sealedEntry is null ? null : MapEntry(sealedEntry);
    }

    private async Task EnsureOpenBlockExistsAsync(CancellationToken cancellationToken)
    {
        var openBlock = await _dbContext.OpenBlocks.SingleOrDefaultAsync(x => x.Id == 1, cancellationToken);
        if (openBlock is not null) return;

        _dbContext.OpenBlocks.Add(new OpenBlockEntity
        {
            Id = 1,
            BlockNumber = 1,
            PreviousHash = "GENESIS",
            CreatedAt = DateTimeOffset.UtcNow
        });
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private static BlockEntry MapEntry(OpenBlockEntryEntity entity)
    {
        return new BlockEntry(
            entity.FileId,
            entity.FileName,
            entity.Version,
            entity.Checksum,
            entity.HashedFile,
            entity.ContentType,
            entity.Content.ToArray(),
            entity.CreatedAt);
    }

    private static BlockEntry MapEntry(SealedBlockEntryEntity entity)
    {
        return new BlockEntry(
            entity.FileId,
            entity.FileName,
            entity.Version,
            entity.Checksum,
            entity.HashedFile,
            entity.ContentType,
            entity.Content.ToArray(),
            entity.CreatedAt);
    }

    private static BlockEntry MapEntryToDomain(OpenBlockEntryEntity entity)
    {
        return MapEntry(entity);
    }

    private static OpenBlock MapOpenBlock(OpenBlockEntity entity)
    {
        return new OpenBlock(
            entity.BlockNumber,
            entity.PreviousHash,
            entity.CreatedAt,
            entity.Entries.OrderBy(x => x.Id).Select(MapEntry).ToArray());
    }

    private static SealedBlock MapSealedBlock(SealedBlockEntity entity)
    {
        return new SealedBlock(
            entity.BlockNumber,
            entity.PreviousHash,
            entity.BlockHash,
            entity.CreatedAt,
            entity.SealedAt,
            entity.Entries.OrderBy(x => x.Id).Select(MapEntry).ToArray());
    }

    private static string ComputeBlockHash(int blockNumber, string previousHash, IReadOnlyList<BlockEntry> entries)
    {
        var payload = new StringBuilder()
            .Append(blockNumber)
            .Append('|')
            .Append(previousHash);

        foreach (var entry in entries)
        {
            payload
                .Append('|').Append(entry.FileId)
                .Append('|').Append(entry.FileName)
                .Append('|').Append(entry.Version)
                .Append('|').Append(entry.Checksum)
                .Append('|').Append(entry.HashedFile)
                .Append('|').Append(entry.ContentType)
                .Append('|').Append(entry.CreatedAt.ToString("O"));
        }

        return Convert.ToHexString(MD5.HashData(Encoding.UTF8.GetBytes(payload.ToString())));
    }
}
