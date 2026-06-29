namespace TccPrototype.Application;

public sealed record ChainValidationResult(IReadOnlyList<ChainValidationIssue> Issues)
{
    public bool IsValid => Issues.Count == 0;
}
