namespace TccPrototype.Application;

public sealed record FileContentResult(
    Guid FileId,
    int Version,
    string FileName,
    string ContentType,
    byte[] Content);
