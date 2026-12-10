namespace Preflight.Core.Access.Pipeline.Interface;

public sealed record PipelineDefinition(int Version, string Name, IReadOnlyList<PipelineStep> Steps, string? Base = null);
