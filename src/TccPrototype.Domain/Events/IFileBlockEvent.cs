namespace TccPrototype.Domain.Events;

public interface IFileBlockEvent
{
    Guid FileId { get; }

    string FileName { get; }

    int Version { get; }

    string Checksum { get; }

    string HashedFile { get; }

    string ContentType { get; }

    byte[] Content { get; }

    DateTimeOffset CreatedAt { get; }
}
