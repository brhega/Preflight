using Preflight.Core.Access.Run.Interface;

namespace Preflight.Core.Manager.Pipeline.Interface;

public sealed record PipelineEvent(Guid RunId, string Kind, string? StepId = null, string? Output = null, StepResult? Result = null);
