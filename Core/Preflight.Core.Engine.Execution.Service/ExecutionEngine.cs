using Preflight.Core.Engine.Execution.Interface;
using Preflight.Core.Access.Source.Interface;
using Preflight.Core.Access.Pipeline.Interface;
using Preflight.Core.Access.Run.Interface;
using Microsoft.Extensions.FileSystemGlobbing;

namespace Preflight.Core.Engine.Execution.Service;

public sealed class ExecutionEngine : IExecutionEngine
{
    public async Task<ExecutionPlan> PlanAsync(PipelineInput input, SourceContext source, StepType? filter, CancellationToken token)
    {
        var errors = await DefinitionValidation.CheckAsync(input.Definition, source.Worktree, token);
        if (errors.Count > 0) return new(input, source, filter, [], errors);
        var steps = input.Definition.Steps.Select(step => Recommend(step, source, filter)).ToArray();
        var plan = new ExecutionPlan(input, source, filter, steps, []);
        return Select(plan, steps.Where(s => s.Selected).Select(s => s.Step.Id).ToArray());
    }

    private static PlannedStep Recommend(PipelineStep step, SourceContext source, StepType? filter)
    {
        if (filter != null && filter != step.Type) return new(step, false, "Excluded by execution mode");
        if (source.Base == null) return new(step, true, "No comparison supplied. All checks recommended.");
        if (step.Include.Count + step.Exclude.Count == 0) return new(step, true, "Always recommended");
        var matcher = new Matcher(StringComparison.Ordinal);
        matcher.AddIncludePatterns(step.Include.Count == 0 ? [["**/*"]] : [step.Include]);
        matcher.AddExcludePatterns([step.Exclude]);
        var match = matcher.Match(source.ChangedPaths).Files.FirstOrDefault();
        return match.Path == null ? new(step, false, "No matching changed paths") : new(step, true, "Matched " + match.Path);
    }

    public ExecutionPlan Select(ExecutionPlan plan, IReadOnlyList<string> ids)
    {
        if (plan.Steps.Count == 0) return plan;
        var requested = ids.ToHashSet(StringComparer.Ordinal);
        var selected = new HashSet<string>(StringComparer.Ordinal);
        var errors = new List<string>();
        var reasons = new Dictionary<string, string>();
        foreach (var id in requested)
        {
            var item = plan.Steps.FirstOrDefault(s => s.Step.Id == id);
            if (item == null) errors.Add("Unknown selection: " + id);
            else if (plan.Filter == null || item.Step.Type == plan.Filter) selected.Add(id);
        }
        // Prerequisites must occur earlier. One reverse pass closes the selection.
        foreach (var item in plan.Steps.Reverse().Where(s => selected.Contains(s.Step.Id)))
            foreach (var required in item.Step.Requires)
            {
                if (plan.Filter == StepType.Deterministic && plan.Steps.Any(s => s.Step.Id == required && s.Step.Type == StepType.Agentic))
                    errors.Add($"Deterministic step '{item.Step.Id}' requires agentic review '{required}'. Use full mode to run both.");
                else if (selected.Add(required))
                    reasons[required] = "Required by " + item.Step.Id;
            }
        foreach (var id in requested.Except(selected))
            errors.Add("Selection is outside the execution mode and is not required: " + id);
        var steps = plan.Steps.Select(item =>
        {
            var active = selected.Contains(item.Step.Id);
            var reason = reasons.GetValueOrDefault(item.Step.Id) ?? (active == item.Selected
                ? item.Reason : active ? "Selected by user" : "Skipped by user");
            return new PlannedStep(item.Step, active, reason);
        }).ToArray();
        return plan with { Steps = steps, Errors = errors };
    }

    public StepResult? Skip(PlannedStep item, IReadOnlyList<StepResult> previous, string? stopped)
    {
        var step = item.Step;
        var reason = item.Selected ? stopped : item.Reason;
        if (item.Selected && reason == null)
        {
            var failed = previous.FirstOrDefault(s => step.Requires.Contains(s.Id) && s.Outcome is not (Outcome.Passed or Outcome.Findings));
            if (failed != null) reason = "Prerequisite did not pass: " + failed.Id;

        }
        return reason == null ? null : new(step.Id, step.Name, step.Type, item.Selected,
            item.Selected ? ExecutionStatus.NotRun : ExecutionStatus.Skipped, Outcome.NotEvaluated,
            TimeSpan.Zero, null, reason, []);
    }

    public Task<StepResult> ExecuteAsync(PipelineStep step, ExecutionPlan plan, RunLocation run, Action<string> output, CancellationToken token)
        => CommandExecution.RunAsync(step, plan, run, output, token);

    public Outcome Aggregate(IReadOnlyList<StepResult> results, bool cancelled, bool stale)
    {
        if (cancelled) return Outcome.Cancelled;
        if (results.Any(s => s.Outcome == Outcome.Failed)) return Outcome.Failed;
        if (stale) return Outcome.Stale;
        if (results.All(s => !s.Selected)) return Outcome.NoChecks;
        if (results.Any(s => s.Selected && s.Outcome == Outcome.NotEvaluated)) return Outcome.Failed;
        return results.Any(s => s.Outcome == Outcome.Findings) ? Outcome.Findings : Outcome.Passed;
    }
}
