using Microsoft.VisualStudio.TestTools.UnitTesting;
using Preflight.Core.Access.Pipeline.Interface;
using Preflight.Core.Access.Run.Interface;
using Preflight.Core.Access.Source.Interface;
using Preflight.Core.Engine.Execution.Interface;
using Preflight.Core.Manager.Pipeline.Interface;
using Preflight.Core.Manager.Pipeline.Service;

namespace Preflight.Core.UnitTests;

[TestClass]
public sealed class PipelineManagerTests
{
    [TestMethod]
    public async Task CancellationAfterFirstCompletionSavesTheRemainingSelectionAndFinalResult()
    {
        var steps = new[] { "first", "next" }.Select(id => new PipelineStep
        {
            Id = id, Name = id, Type = StepType.Deterministic, Executable = "unused"
        }).ToArray();
        var inputs = new Inputs(new("pipeline", "definition", new(1, "test", steps)),
            new("worktree", "key", null, "head", null, null, null, [], [], "source"));
        var evidence = new Evidence();
        var engine = new Engine();
        var manager = new PipelineManager(inputs, inputs, evidence, engine);
        var plan = await manager.PlanAsync(new("pipeline", "worktree"));
        using var stop = new CancellationTokenSource();
        var events = new List<PipelineEvent>();
        var result = await manager.RunAsync(plan, update =>
        {
            events.Add(update);
            if (update.Kind == "StepCompleted") stop.Cancel();
        }, stop.Token);

        CollectionAssert.AreEqual(new[] { "first" }, engine.Executed);
        CollectionAssert.AreEqual(new[] { ExecutionStatus.Completed, ExecutionStatus.NotRun },
            evidence.Steps.Select(step => step.Execution).ToArray());
        Assert.IsTrue(evidence.Steps[1].Selected);
        Assert.Contains("cancel", evidence.Steps[1].Reason!, StringComparison.OrdinalIgnoreCase);
        Assert.AreEqual(Outcome.Cancelled, result.Outcome);
        Assert.AreSame(result, evidence.Final);
        CollectionAssert.AreEqual(new[] { "PipelineStarted", "StepStarted", "StepOutput", "StepCompleted", "StepSkipped", "PipelineCompleted" },
            events.Select(update => update.Kind).ToArray());
        Assert.IsTrue(events.All(update => update.RunId == result.Location.Id));
    }

    private sealed class Inputs(PipelineInput input, SourceContext source) : IPipelineAccess, ISourceAccess
    {
        public Task<PipelineInput> ReadAsync(string path, CancellationToken token) => Task.FromResult(input);
        public Task<SourceContext> InspectAsync(string directory, string? comparison, CancellationToken token) => Task.FromResult(source);
        public Task<string?> RepositoryKeyAsync(string directory, CancellationToken token) => Task.FromResult<string?>(source.RepositoryKey);
    }

    private sealed class Evidence : IRunAccess
    {
        public List<StepResult> Steps { get; } = [];
        public RunResult? Final { get; private set; }
        public RunLocation Create(string repositoryKey) => new(Guid.NewGuid(), "evidence");
        public Task SaveAsync(RunLocation run, StepResult result) { Steps.Add(result); return Task.CompletedTask; }
        public Task SaveAsync(RunResult result) { Final = result; return Task.CompletedTask; }
        public Task<IReadOnlyList<RunResult>> HistoryAsync(string? repositoryKey, Guid? id, CancellationToken token)
            => throw new NotSupportedException();
    }

    private sealed class Engine : IExecutionEngine
    {
        public List<string> Executed { get; } = [];
        public Task<ExecutionPlan> PlanAsync(PipelineInput input, SourceContext source, StepType? filter, CancellationToken token)
            => Task.FromResult(new ExecutionPlan(input, source, filter, input.Definition.Steps.Select(s => new PlannedStep(s, true, "Always")).ToArray(), []));
        public ExecutionPlan Select(ExecutionPlan plan, IReadOnlyList<string> ids) => plan;
        public StepResult? Skip(PlannedStep step, IReadOnlyList<StepResult> previous, string? stopped)
            => stopped == null ? null : new(step.Step.Id, step.Step.Name, step.Step.Type, true, ExecutionStatus.NotRun, Outcome.NotEvaluated, TimeSpan.Zero, null, stopped, []);
        public Task<StepResult> ExecuteAsync(PipelineStep step, ExecutionPlan plan, RunLocation run, Action<string> output, CancellationToken token)
        {
            Executed.Add(step.Id);
            output("finished");
            return Task.FromResult(new StepResult(step.Id, step.Name, step.Type, true, ExecutionStatus.Completed, Outcome.Passed, TimeSpan.Zero, 0, null, []));
        }
        public Outcome Aggregate(IReadOnlyList<StepResult> results, bool cancelled, bool stale) => cancelled ? Outcome.Cancelled : Outcome.Passed;
    }
}
