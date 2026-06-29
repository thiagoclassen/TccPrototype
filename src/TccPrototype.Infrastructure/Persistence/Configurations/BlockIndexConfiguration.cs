using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TccPrototype.Infrastructure.Persistence.Entities;

namespace TccPrototype.Infrastructure.Persistence.Configurations;

public sealed class BlockIndexConfiguration : IEntityTypeConfiguration<BlockIndexEntity>
{
    public void Configure(EntityTypeBuilder<BlockIndexEntity> builder)
    {
        builder.ToTable("BlockIndex");

        builder.HasKey(x => new { x.FileId, x.Version });
        builder.Property(x => x.FileId).IsRequired();
        builder.Property(x => x.Version).IsRequired();
        builder.Property(x => x.BlockNumber).IsRequired();

        builder.HasIndex(x => x.BlockNumber);
    }
}
