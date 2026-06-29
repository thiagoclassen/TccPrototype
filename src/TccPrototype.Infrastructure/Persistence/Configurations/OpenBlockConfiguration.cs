using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TccPrototype.Infrastructure.Persistence.Entities;

namespace TccPrototype.Infrastructure.Persistence.Configurations;

public sealed class OpenBlockConfiguration : IEntityTypeConfiguration<OpenBlockEntity>
{
    public void Configure(EntityTypeBuilder<OpenBlockEntity> builder)
    {
        builder.ToTable("OpenBlocks");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.BlockNumber).IsRequired();
        builder.Property(x => x.PreviousHash).IsRequired().HasMaxLength(128);
        builder.Property(x => x.CreatedAt).IsRequired();
        builder.HasIndex(x => x.BlockNumber).IsUnique();

        builder.HasMany(x => x.Entries)
            .WithOne(x => x.OpenBlock)
            .HasForeignKey(x => x.OpenBlockId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
