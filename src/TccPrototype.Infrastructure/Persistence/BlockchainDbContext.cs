
using Microsoft.EntityFrameworkCore;
using TccPrototype.Domain.Entities;
using TccPrototype.Infrastructure.Persistence.Configurations;
using TccPrototype.Infrastructure.Persistence.Entities;

namespace TccPrototype.Infrastructure.Persistence;

public sealed class BlockchainDbContext : DbContext
{
    public BlockchainDbContext(DbContextOptions<BlockchainDbContext> options)
        : base(options)
    {
    }

    public DbSet<OpenBlockEntity> OpenBlocks => Set<OpenBlockEntity>();
    public DbSet<OpenBlockEntryEntity> OpenBlockEntries => Set<OpenBlockEntryEntity>();
    public DbSet<SealedBlockEntity> SealedBlocks => Set<SealedBlockEntity>();
    public DbSet<SealedBlockEntryEntity> SealedBlockEntries => Set<SealedBlockEntryEntity>();
    public DbSet<BlockIndexEntity> BlockIndex => Set<BlockIndexEntity>();
    public DbSet<SealedWriteLockEntity> SealedWriteLocks => Set<SealedWriteLockEntity>();
    public DbSet<FileVersion> FileVersions => Set<FileVersion>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new OpenBlockConfiguration());
        modelBuilder.ApplyConfiguration(new OpenBlockEntryConfiguration());
        modelBuilder.ApplyConfiguration(new SealedBlockConfiguration());
        modelBuilder.ApplyConfiguration(new SealedBlockEntryConfiguration());
        modelBuilder.ApplyConfiguration(new BlockIndexConfiguration());
        modelBuilder.ApplyConfiguration(new SealedWriteLockConfiguration());
        modelBuilder.ApplyConfiguration(new FileVersionConfiguration());
    }
}
