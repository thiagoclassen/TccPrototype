namespace TccPrototype.Domain.Events;

public sealed record BlockSealedEvent(
    int BlockNumber,
    string PreviousHash,
    string BlockHash,
    DateTimeOffset SealedAt);
