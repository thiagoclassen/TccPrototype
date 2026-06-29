namespace TccPrototype.Infrastructure.Persistence.Entities;

public sealed class OpenBlockEntryEntity
{
    public int Id { get; set; }

    public int OpenBlockId { get; set; }

    public OpenBlockEntity? OpenBlock { get; set; }

    public Guid FileId { get; set; }

    public string FileName { get; set; } = string.Empty;

    public int Version { get; set; }

    public string Checksum { get; set; } = string.Empty;

    public string HashedFile { get; set; } = string.Empty;

    public string ContentType { get; set; } = "application/octet-stream";

    public byte[] Content { get; set; } = [];

    public DateTimeOffset CreatedAt { get; set; }
}
