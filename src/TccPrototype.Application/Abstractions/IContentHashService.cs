using TccPrototype.Application;

namespace TccPrototype.Application.Abstractions;

public interface IContentHashService
{
    ContentHashes Compute(byte[] content);
}
