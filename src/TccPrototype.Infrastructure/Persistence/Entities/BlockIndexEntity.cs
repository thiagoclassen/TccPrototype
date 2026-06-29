namespace TccPrototype.Infrastructure.Persistence.Entities;

public sealed class BlockIndexEntity
{
    public Guid FileId { get; set; }

    public int Version { get; set; }

    public int BlockNumber { get; set; }
}
