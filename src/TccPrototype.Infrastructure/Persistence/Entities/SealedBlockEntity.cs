namespace TccPrototype.Infrastructure.Persistence.Entities;

public sealed class SealedBlockEntity
{
    public int BlockNumber { get; set; }

    public string PreviousHash { get; set; } = string.Empty;

    public string BlockHash { get; set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset SealedAt { get; set; }

    public ICollection<SealedBlockEntryEntity> Entries { get; set; } = [];
}
