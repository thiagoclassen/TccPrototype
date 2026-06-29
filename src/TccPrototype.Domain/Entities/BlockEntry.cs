namespace TccPrototype.Domain.Entities;

public sealed record BlockEntry(
    Guid FileId,
    string FileName,
    int Version,
    string Checksum,
    string HashedFile,
    string ContentType,
    byte[] Content,
    DateTimeOffset CreatedAt);
