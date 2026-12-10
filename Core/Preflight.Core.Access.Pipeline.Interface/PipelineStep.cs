namespace Preflight.Core.Access.Pipeline.Interface;

public sealed record PipelineStep
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public string? Description { get; init; }
    public required StepType Type { get; init; }
    public required string Executable { get; init; }
    public IReadOnlyList<string> Arguments { get; init; } = [];
    public string WorkingDirectory { get; init; } = ".";
    public IReadOnlyList<string> Include { get; init; } = [];
    public IReadOnlyList<string> Exclude { get; init; } = [];
    public IReadOnlyList<string> Requires { get; init; } = [];
    public FailureBehavior OnFailure { get; init; } = FailureBehavior.Stop;
    public int TimeoutSeconds { get; init; } = 1800;
    public string? Rules { get; init; }
    public string? Schema { get; init; }
    public string? ResultFile { get; init; }
    public ResultFormat? Format { get; init; }
    public bool CreatedByPrerequisite { get; init; }
}
