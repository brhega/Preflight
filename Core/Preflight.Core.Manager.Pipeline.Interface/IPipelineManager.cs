using Preflight.Core.Engine.Execution.Interface;
using Preflight.Core.Access.Run.Interface;

namespace Preflight.Core.Manager.Pipeline.Interface;

public interface IPipelineManager
{
    Task<IReadOnlyList<string>> ValidateAsync(PipelineRequest request, CancellationToken token = default);
    Task<ExecutionPlan> PlanAsync(PipelineRequest request, CancellationToken token = default);
    ExecutionPlan Select(ExecutionPlan plan, IReadOnlyList<string> ids);
    Task<RunResult> RunAsync(ExecutionPlan confirmed, Action<PipelineEvent>? observe = null, CancellationToken token = default);
    Task<IReadOnlyList<RunResult>> HistoryAsync(string directory, Guid? id = null, bool latestOnly = false, CancellationToken token = default);
}
