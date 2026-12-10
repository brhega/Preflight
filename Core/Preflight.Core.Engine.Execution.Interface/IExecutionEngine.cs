using Preflight.Core.Access.Pipeline.Interface;
using Preflight.Core.Access.Source.Interface;
using Preflight.Core.Access.Run.Interface;

namespace Preflight.Core.Engine.Execution.Interface;

public interface IExecutionEngine
{
    Task<ExecutionPlan> PlanAsync(PipelineInput input, SourceContext source, StepType? filter, CancellationToken token);
    ExecutionPlan Select(ExecutionPlan plan, IReadOnlyList<string> ids);
    StepResult? Skip(PlannedStep step, IReadOnlyList<StepResult> previous, string? stopped);
    Task<StepResult> ExecuteAsync(PipelineStep step, ExecutionPlan plan, RunLocation run,
        Action<string> output, CancellationToken token);
    Outcome Aggregate(IReadOnlyList<StepResult> results, bool cancelled, bool stale);
}
