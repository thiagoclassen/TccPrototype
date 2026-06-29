namespace TccPrototype.Infrastructure.Persistence.Entities;

public sealed class OpenBlockEntity
{
    public int Id { get; set; }

    public int BlockNumber { get; set; }

    public string PreviousHash { get; set; } = "GENESIS";

    public DateTimeOffset CreatedAt { get; set; }

    public ICollection<OpenBlockEntryEntity> Entries { get; set; } = [];
}
