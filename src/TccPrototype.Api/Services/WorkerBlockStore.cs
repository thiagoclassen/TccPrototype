using System.Security.Cryptography;
using System.Text;
using TccPrototype.Domain.Entities;
using TccPrototype.Domain.Events;

namespace TccPrototype.Api.Services;

public sealed class WorkerBlockStore
{
    private readonly object _gate = new();
    private readonly List<BlockEntry> _pendingEntries = [];
    private int _blockNumber = 1;
    private string _previousHash = "GENESIS";
    private DateTimeOffset _createdAt = DateTimeOffset.UtcNow;

    public void Append(IFileBlockEvent fileBlockEvent)
    {
        lock (_gate)
        {
            _pendingEntries.Add(CloneEntry(new BlockEntry(
                fileBlockEvent.FileId,
                fileBlockEvent.FileName,
                fileBlockEvent.Version,
                fileBlockEvent.Checksum,
                fileBlockEvent.HashedFile,
                fileBlockEvent.ContentType,
                fileBlockEvent.Content,
                fileBlockEvent.CreatedAt)));
        }
    }

    public void Seed(OpenBlock openBlock)
    {
        lock (_gate)
        {
            _blockNumber = openBlock.BlockNumber;
            _previousHash = openBlock.PreviousHash;
            _createdAt = openBlock.CreatedAt;
            _pendingEntries.Clear();
            _pendingEntries.AddRange(SnapshotEntries(openBlock.Entries));
        }
    }

    public OpenBlock GetCurrentBlock()
    {
        lock (_gate)
        {
            return new OpenBlock(
                _blockNumber,
                _previousHash,
                _createdAt,
                SnapshotEntries(_pendingEntries));
        }
    }

    public void SealCurrentBlock(DateTimeOffset sealedAt)
    {
        lock (_gate)
        {
            var sealedHash = ComputeBlockHash(_blockNumber, _previousHash, _pendingEntries);
            _previousHash = sealedHash;
            _blockNumber += 1;
            _pendingEntries.Clear();
            _createdAt = sealedAt;
        }
    }

    public void ApplySealedBlock(int blockNumber, string blockHash, DateTimeOffset sealedAt)
    {
        lock (_gate)
        {
            _previousHash = blockHash;
            _blockNumber = blockNumber + 1;
            _pendingEntries.Clear();
            _createdAt = sealedAt;
        }
    }

    private static string ComputeBlockHash(int blockNumber, string previousHash, IReadOnlyList<BlockEntry> entries)
    {
        var payload = new StringBuilder()
            .Append(blockNumber)
            .Append('|')
            .Append(previousHash);

        foreach (var entry in entries)
        {
            payload
                .Append('|').Append(entry.FileId)
                .Append('|').Append(entry.FileName)
                .Append('|').Append(entry.Version)
                .Append('|').Append(entry.Checksum)
                .Append('|').Append(entry.HashedFile)
                .Append('|').Append(entry.ContentType)
                .Append('|').Append(entry.CreatedAt.ToString("O"));
        }

        return Convert.ToHexString(MD5.HashData(Encoding.UTF8.GetBytes(payload.ToString())));
    }

    private static IReadOnlyList<BlockEntry> SnapshotEntries(IEnumerable<BlockEntry> entries)
    {
        return entries.Select(CloneEntry).ToArray();
    }

    private static BlockEntry CloneEntry(BlockEntry entry)
    {
        return new BlockEntry(
            entry.FileId,
            entry.FileName,
            entry.Version,
            entry.Checksum,
            entry.HashedFile,
            entry.ContentType,
            entry.Content.ToArray(),
            entry.CreatedAt);
    }
}
