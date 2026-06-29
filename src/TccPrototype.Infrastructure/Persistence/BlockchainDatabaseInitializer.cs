using Microsoft.EntityFrameworkCore;
using TccPrototype.Infrastructure.Persistence.Entities;

namespace TccPrototype.Infrastructure.Persistence;

public sealed class BlockchainDatabaseInitializer
{
    private readonly BlockchainDbContext _dbContext;

    public BlockchainDatabaseInitializer(BlockchainDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await _dbContext.Database.EnsureCreatedAsync(cancellationToken);

        if (!await _dbContext.OpenBlocks.AnyAsync(cancellationToken))
        {
            _dbContext.OpenBlocks.Add(new OpenBlockEntity
            {
                Id = 1,
                BlockNumber = 1,
                PreviousHash = "GENESIS",
                CreatedAt = DateTimeOffset.UtcNow
            });
        }

        if (!await _dbContext.SealedWriteLocks.AnyAsync(cancellationToken))
        {
            _dbContext.SealedWriteLocks.Add(new SealedWriteLockEntity
            {
                Id = 1,
                IsEnabled = false
            });
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _dbContext.Database.ExecuteSqlRawAsync("""
            CREATE TRIGGER IF NOT EXISTS trg_sealed_blocks_no_update
            BEFORE UPDATE ON SealedBlocks
            BEGIN
                SELECT RAISE(ABORT, 'SealedBlocks is read-only');
            END;
            """, cancellationToken);

        await _dbContext.Database.ExecuteSqlRawAsync("""
            CREATE TRIGGER IF NOT EXISTS trg_sealed_blocks_no_delete
            BEFORE DELETE ON SealedBlocks
            BEGIN
                SELECT RAISE(ABORT, 'SealedBlocks is read-only');
            END;
            """, cancellationToken);

        await _dbContext.Database.ExecuteSqlRawAsync("""
            CREATE TRIGGER IF NOT EXISTS trg_sealed_block_entries_no_update
            BEFORE UPDATE ON SealedBlockEntries
            BEGIN
                SELECT RAISE(ABORT, 'SealedBlockEntries is read-only');
            END;
            """, cancellationToken);

        await _dbContext.Database.ExecuteSqlRawAsync("""
            CREATE TRIGGER IF NOT EXISTS trg_sealed_block_entries_no_delete
            BEFORE DELETE ON SealedBlockEntries
            BEGIN
                SELECT RAISE(ABORT, 'SealedBlockEntries is read-only');
            END;
            """, cancellationToken);

        await _dbContext.Database.ExecuteSqlRawAsync("""
            CREATE TRIGGER IF NOT EXISTS trg_block_index_no_update
            BEFORE UPDATE ON BlockIndex
            BEGIN
                SELECT RAISE(ABORT, 'BlockIndex is read-only');
            END;
            """, cancellationToken);

        await _dbContext.Database.ExecuteSqlRawAsync("""
            CREATE TRIGGER IF NOT EXISTS trg_block_index_no_delete
            BEFORE DELETE ON BlockIndex
            BEGIN
                SELECT RAISE(ABORT, 'BlockIndex is read-only');
            END;
            """, cancellationToken);

        await _dbContext.Database.ExecuteSqlRawAsync("""
            CREATE TRIGGER IF NOT EXISTS trg_sealed_blocks_insert_guard
            BEFORE INSERT ON SealedBlocks
            WHEN (SELECT IsEnabled FROM SealedWriteLock WHERE Id = 1) = 0
            BEGIN
                SELECT RAISE(ABORT, 'SealedBlocks is read-only');
            END;
            """, cancellationToken);

        await _dbContext.Database.ExecuteSqlRawAsync("""
            CREATE TRIGGER IF NOT EXISTS trg_sealed_block_entries_insert_guard
            BEFORE INSERT ON SealedBlockEntries
            WHEN (SELECT IsEnabled FROM SealedWriteLock WHERE Id = 1) = 0
            BEGIN
                SELECT RAISE(ABORT, 'SealedBlockEntries is read-only');
            END;
            """, cancellationToken);

        await _dbContext.Database.ExecuteSqlRawAsync("""
            CREATE TRIGGER IF NOT EXISTS trg_block_index_insert_guard
            BEFORE INSERT ON BlockIndex
            WHEN (SELECT IsEnabled FROM SealedWriteLock WHERE Id = 1) = 0
            BEGIN
                SELECT RAISE(ABORT, 'BlockIndex is read-only');
            END;
            """, cancellationToken);
    }
}
