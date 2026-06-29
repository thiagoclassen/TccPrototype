using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TccPrototype.Domain.Entities;

namespace TccPrototype.Infrastructure.Persistence.Configurations;

public sealed class FileVersionConfiguration : IEntityTypeConfiguration<FileVersion>
{
    public void Configure(EntityTypeBuilder<FileVersion> builder)
    {
        builder.ToTable("FileVersions");

        builder.HasKey(x => new { x.FileId, x.Version });

        builder.Property(x => x.FileId).IsRequired();
        builder.Property(x => x.Version).IsRequired();

        builder.Property(x => x.FileName)
            .IsRequired()
            .HasMaxLength(260);

        builder.Property(x => x.ContentType)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(x => x.Checksum)
            .IsRequired()
            .HasMaxLength(128);

        builder.Property(x => x.HashedFile)
            .IsRequired()
            .HasMaxLength(64);

        builder.Property(x => x.Content).IsRequired();
        builder.Property(x => x.CreatedAt).IsRequired();

        builder.HasIndex(x => x.FileId);
    }
}
