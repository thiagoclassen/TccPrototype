namespace TccPrototype.Application;

public sealed record FileUpload(
    string FileName,
    string ContentType,
    byte[] Content);
