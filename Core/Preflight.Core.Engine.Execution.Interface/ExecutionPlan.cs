using Preflight.Core.Access.Pipeline.Interface;
using Preflight.Core.Access.Source.Interface;

namespace Preflight.Core.Engine.Execution.Interface;

public sealed record ExecutionPlan(PipelineInput Input, SourceContext Source, StepType? Filter,
    IReadOnlyList<PlannedStep> Steps, IReadOnlyList<string> Errors);
