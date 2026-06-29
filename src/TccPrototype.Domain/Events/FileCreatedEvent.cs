namespace TccPrototype.Domain.Events;

public sealed record FileCreatedEvent(
    Guid FileId,
    string FileName,
    int Version,
    string Checksum,
    string HashedFile,
    string ContentType,
    byte[] Content,
    DateTimeOffset CreatedAt) : IFileBlockEvent;
