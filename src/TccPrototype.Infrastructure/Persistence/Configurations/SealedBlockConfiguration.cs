using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TccPrototype.Infrastructure.Persistence.Entities;

namespace TccPrototype.Infrastructure.Persistence.Configurations;

public sealed class SealedBlockConfiguration : IEntityTypeConfiguration<SealedBlockEntity>
{
    public void Configure(EntityTypeBuilder<SealedBlockEntity> builder)
    {
        builder.ToTable("SealedBlocks");

        builder.HasKey(x => x.BlockNumber);
        builder.Property(x => x.BlockNumber).ValueGeneratedNever();
        builder.Property(x => x.PreviousHash).IsRequired().HasMaxLength(128);
        builder.Property(x => x.BlockHash).IsRequired().HasMaxLength(64);
        builder.Property(x => x.CreatedAt).IsRequired();
        builder.Property(x => x.SealedAt).IsRequired();

        builder.HasMany(x => x.Entries)
            .WithOne(x => x.Block)
            .HasForeignKey(x => x.BlockNumber)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
