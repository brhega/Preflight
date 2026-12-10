using Preflight.Core.Access.Pipeline.Interface;

namespace Preflight.Core.Engine.Execution.Interface;

public sealed record PlannedStep(PipelineStep Step, bool Selected, string Reason);
