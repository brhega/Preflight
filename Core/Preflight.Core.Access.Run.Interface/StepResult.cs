using Preflight.Core.Access.Pipeline.Interface;

namespace Preflight.Core.Access.Run.Interface;

public sealed record StepResult(string Id, string Name, StepType Type, bool Selected,
    ExecutionStatus Execution, Outcome Outcome, TimeSpan Duration, int? ExitCode, string? Reason,
    IReadOnlyList<Finding> Findings, string? Stdout = null, string? Stderr = null, string? Evidence = null)
{
    public StepCommand? Command { get; init; }
    public string? RulesText { get; init; }
    public string? Prompt { get; init; }
}
