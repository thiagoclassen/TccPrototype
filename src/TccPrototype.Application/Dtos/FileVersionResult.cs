namespace TccPrototype.Application;

public sealed record FileVersionResult(
    Guid FileId,
    int Version,
    string FileName,
    string ContentType,
    string Checksum,
    string HashedFile,
    DateTimeOffset CreatedAt);
