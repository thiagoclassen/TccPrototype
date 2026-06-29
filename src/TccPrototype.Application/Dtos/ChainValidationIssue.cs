namespace TccPrototype.Application;

public sealed record ChainValidationIssue(
    ChainValidationIssueType IssueType,
    int? BlockNumber,
    string? BlockHash,
    string Message,
    IReadOnlyList<int> RelatedBlockNumbers);
