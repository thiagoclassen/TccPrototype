namespace TccPrototype.Domain.Entities;

public sealed class FileVersion
{
    public Guid FileId { get; set; }

    public int Version { get; set; }

    public string FileName { get; set; } = string.Empty;

    public string ContentType { get; set; } = "application/octet-stream";

    public string Checksum { get; set; } = string.Empty;

    public string HashedFile { get; set; } = string.Empty;

    public byte[] Content { get; set; } = Array.Empty<byte>();

    public DateTimeOffset CreatedAt { get; set; }
}
