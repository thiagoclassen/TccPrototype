namespace TccPrototype.Domain.Entities;

public interface IBlockView
{
    int BlockNumber { get; }

    string PreviousHash { get; }

    string? Hash { get; }

    bool IsSealed { get; }

    DateTimeOffset CreatedAt { get; }

    DateTimeOffset? SealedAt { get; }

    IReadOnlyList<BlockEntry> Entries { get; }
}

public sealed record OpenBlock(
    int BlockNumber,
    string PreviousHash,
    DateTimeOffset CreatedAt,
    IReadOnlyList<BlockEntry> Entries) : IBlockView
{
    public string? Hash => null;

    public bool IsSealed => false;

    public DateTimeOffset? SealedAt => null;
}

public sealed record SealedBlock(
    int BlockNumber,
    string PreviousHash,
    string Hash,
    DateTimeOffset CreatedAt,
    DateTimeOffset SealedAt,
    IReadOnlyList<BlockEntry> Entries) : IBlockView
{
    public bool IsSealed => true;

    DateTimeOffset? IBlockView.SealedAt => SealedAt;
}
