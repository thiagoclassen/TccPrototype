using System.Security.Cryptography;
using TccPrototype.Application.Abstractions;
using TccPrototype.Application;

namespace TccPrototype.Infrastructure.Hashing;

public sealed class ContentHashService : IContentHashService
{
    public ContentHashes Compute(byte[] content)
    {
        var checksum = Convert.ToHexString(SHA256.HashData(content));
        var hashedFile = Convert.ToHexString(MD5.HashData(content));
        return new ContentHashes(checksum, hashedFile);
    }
}
