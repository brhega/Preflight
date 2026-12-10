namespace Preflight.Core.Access.Pipeline.Interface;

public sealed record PipelineInput(string Path, string Fingerprint, PipelineDefinition Definition);
