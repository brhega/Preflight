using Preflight.Core.Access.Pipeline.Interface;
using Preflight.Core.Access.Source.Interface;
using Preflight.Core.Access.Run.Interface;
using Preflight.Core.Manager.Pipeline.Interface;
using Preflight.Core.Engine.Execution.Interface;

namespace Preflight.Core.Manager.Pipeline.Service;

public sealed class PipelineManager(IPipelineAccess pipelines, ISourceAccess source, IRunAccess runs, IExecutionEngine engine) : IPipelineManager
{
    public async Task<IReadOnlyList<string>> ValidateAsync(PipelineRequest request, CancellationToken token = default)
    {
        try { return (await PlanAsync(request, token)).Errors; }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException)
        { return [ex.Message]; }
    }

    public async Task<ExecutionPlan> PlanAsync(PipelineRequest request, CancellationToken token = default)
    {
        var input = await pipelines.ReadAsync(request.Configuration, token);
        var context = await source.InspectAsync(request.Directory, request.Base ?? input.Definition.Base, token);
        return await engine.PlanAsync(input, context, request.Filter, token);
    }

    public ExecutionPlan Select(ExecutionPlan plan, IReadOnlyList<string> ids) => engine.Select(plan, ids);

    public async Task<RunResult> RunAsync(ExecutionPlan confirmed, Action<PipelineEvent>? observe = null, CancellationToken token = default)
    {
        RequireValid(confirmed);
        var request = new PipelineRequest(confirmed.Input.Path, confirmed.Source.Worktree, confirmed.Source.Base, confirmed.Filter);
        var fresh = await PlanAsync(request, token);
        var plan = engine.Select(fresh, confirmed.Steps.Where(s => s.Selected).Select(s => s.Step.Id).ToArray());
        RequireValid(plan);
        if (fresh.Input.Fingerprint != confirmed.Input.Fingerprint || fresh.Source.Fingerprint != confirmed.Source.Fingerprint)
            throw new InvalidOperationException("The definition or source changed after planning. Prepare and confirm a new plan.");
        var run = runs.Create(plan.Source.RepositoryKey);
        var started = DateTimeOffset.UtcNow;
        var results = new List<StepResult>();
        string? stopped = null;
        string? warning = null;
        Publish("PipelineStarted");
        foreach (var item in plan.Steps)
        {
            if (token.IsCancellationRequested) stopped = "Run cancelled";
            var result = engine.Skip(item, results, stopped);
            if (result == null)
            {
                Publish("StepStarted", item.Step.Id);
                result = await engine.ExecuteAsync(item.Step, plan, run, line => Publish("StepOutput", item.Step.Id, line), token);
                if (result.Outcome == Outcome.Failed && item.Step.OnFailure == FailureBehavior.Stop)
                    stopped = "Stopped after " + item.Step.Id;
            }
            await runs.SaveAsync(run, result);
            results.Add(result);
            Publish(result.Execution is ExecutionStatus.Skipped or ExecutionStatus.NotRun ? "StepSkipped" : "StepCompleted", item.Step.Id, result: result);
            if (result.Selected && result.Execution != ExecutionStatus.NotRun && warning == null && !token.IsCancellationRequested)
                warning = await CheckStateAsync(plan, token);
        }

        var outcome = engine.Aggregate(results, token.IsCancellationRequested, warning != null);
        var final = new RunResult(1, run, plan.Input.Definition.Name, plan.Input.Path, plan.Input.Fingerprint, plan.Source,
            started, DateTimeOffset.UtcNow, outcome, warning, results.AsReadOnly());
        await runs.SaveAsync(final);
        Publish("PipelineCompleted");
        return final;

        void Publish(string kind, string? step = null, string? output = null, StepResult? result = null)
        {
            try { observe?.Invoke(new(run.Id, kind, step, output, result)); }
            catch (Exception) { /* A presentation failure must not interrupt evidence collection. */ }
        }
    }

    private async Task<string?> CheckStateAsync(ExecutionPlan plan, CancellationToken token)
    {
        try
        {
            var current = await source.InspectAsync(plan.Source.Worktree, plan.Source.Base, token);
            var input = await pipelines.ReadAsync(plan.Input.Path, token);
            return current.Fingerprint == plan.Source.Fingerprint && input.Fingerprint == plan.Input.Fingerprint
                ? null : "Source, comparison, pipeline or rules changed during verification. Rerun against the current state.";
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { return "Source recheck cancelled."; }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException)
        { return "Could not recheck the evaluated state: " + ex.Message; }
    }

    public async Task<IReadOnlyList<RunResult>> HistoryAsync(string directory, Guid? id = null, bool latestOnly = false, CancellationToken token = default)
    {
        var key = id == null ? await source.RepositoryKeyAsync(directory, token) : null;
        var history = await runs.HistoryAsync(key, id, token);
        return latestOnly && key != null ? history.Take(1).ToArray() : history;
    }

    private static void RequireValid(ExecutionPlan plan)
    {
        if (plan.Errors.Count > 0) throw new InvalidDataException(string.Join(Environment.NewLine, plan.Errors));
    }
}
