namespace Preflight.Core.Access.Run.Interface;

public sealed record Finding(string Description, string? Severity = null, string? File = null,
    int? Line = null, string? RuleId = null, string? RuleReference = null,
    string? Rationale = null, string? Recommendation = null);
