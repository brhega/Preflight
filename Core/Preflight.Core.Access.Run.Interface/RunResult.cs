using Preflight.Core.Access.Source.Interface;

namespace Preflight.Core.Access.Run.Interface;

public sealed record RunResult(int Version, RunLocation Location, string Pipeline, string Configuration,
    string DefinitionFingerprint, SourceContext Source, DateTimeOffset Started, DateTimeOffset Finished,
    Outcome Outcome, string? StateWarning, IReadOnlyList<StepResult> Steps)
{
    public int FindingCount => Steps.Sum(step => step.Findings.Count);
}
