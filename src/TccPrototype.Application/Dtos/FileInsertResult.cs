namespace TccPrototype.Application;

public sealed record FileInsertResult(
    Guid FileId,
    int Version,
    string FileName,
    string ContentType,
    string Checksum,
    string HashedFile,
    string DownloadUrl);
