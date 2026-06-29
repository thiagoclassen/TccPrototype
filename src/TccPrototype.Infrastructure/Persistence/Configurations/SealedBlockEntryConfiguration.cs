using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TccPrototype.Infrastructure.Persistence.Entities;

namespace TccPrototype.Infrastructure.Persistence.Configurations;

public sealed class SealedBlockEntryConfiguration : IEntityTypeConfiguration<SealedBlockEntryEntity>
{
    public void Configure(EntityTypeBuilder<SealedBlockEntryEntity> builder)
    {
        builder.ToTable("SealedBlockEntries");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.BlockNumber).IsRequired();
        builder.Property(x => x.FileId).IsRequired();
        builder.Property(x => x.FileName).IsRequired().HasMaxLength(260);
        builder.Property(x => x.Version).IsRequired();
        builder.Property(x => x.Checksum).IsRequired().HasMaxLength(128);
        builder.Property(x => x.HashedFile).IsRequired().HasMaxLength(64);
        builder.Property(x => x.ContentType).IsRequired().HasMaxLength(100);
        builder.Property(x => x.Content).IsRequired();
        builder.Property(x => x.CreatedAt).IsRequired();

        builder.HasIndex(x => new { x.FileId, x.Version }).IsUnique();
        builder.HasIndex(x => x.BlockNumber);
    }
}
