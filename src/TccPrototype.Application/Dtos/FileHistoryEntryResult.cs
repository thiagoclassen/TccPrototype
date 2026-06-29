namespace TccPrototype.Application;

public sealed record FileHistoryEntryResult(
    Guid FileId,
    string FileName,
    int Version,
    string Checksum,
    string HashedFile,
    string ContentType,
    DateTimeOffset CreatedAt,
    int BlockNumber,
    string DownloadUrl);
