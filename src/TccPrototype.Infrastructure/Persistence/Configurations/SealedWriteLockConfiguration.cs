using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TccPrototype.Infrastructure.Persistence.Entities;

namespace TccPrototype.Infrastructure.Persistence.Configurations;

public sealed class SealedWriteLockConfiguration : IEntityTypeConfiguration<SealedWriteLockEntity>
{
    public void Configure(EntityTypeBuilder<SealedWriteLockEntity> builder)
    {
        builder.ToTable("SealedWriteLock");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.IsEnabled).IsRequired();
    }
}
