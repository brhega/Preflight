using Microsoft.VisualStudio.TestTools.UnitTesting;
using Preflight.Core.Access.Pipeline.Interface;
using Preflight.Core.Engine.Execution.Interface;
using Preflight.Core.Engine.Execution.Service;
using Preflight.Core.Access.Source.Interface;
using Preflight.Core.Access.Run.Interface;

namespace Preflight.Core.UnitTests;

[TestClass]
public sealed class PlanningTests
{
    private static readonly ExecutionEngine Engine = new();
    private static readonly SourceContext Source = new(Environment.CurrentDirectory, "test", null, "head", "main", "main", "merge",
        ["shared/contract.cs", "app/form.ts"], [], "state");
    private static PipelineStep Step(string id) => new() { Id = id, Name = id, Type = StepType.Deterministic, Executable = "dotnet" };

    [TestMethod]
    public async Task SharedChangesSelectBothConsumersAndFilteredSetupFollowsItsDependent()
    {
        var setup = Step("setup") with { Include = ["setup/**"] };
        var backend = Step("backend") with { Include = ["shared/**"] };
        var review = Step("review") with { Type = StepType.Agentic, Include = ["shared/**"],
            Requires = ["setup"], Rules = typeof(PlanningTests).Assembly.Location, ResultFile = "review.json", Format = ResultFormat.Findings };
        var input = new PipelineInput("pipeline", "digest", new(1, "example", [setup, backend, review]));
        var mixed = await Engine.PlanAsync(input, Source, null, default);
        Assert.IsEmpty(mixed.Errors);
        Assert.IsTrue(mixed.Steps.All(s => s.Selected));
        var filtered = await Engine.PlanAsync(input, Source, StepType.Agentic, default);
        CollectionAssert.AreEqual(new[] { "setup", "review" }, filtered.Steps.Where(s => s.Selected).Select(s => s.Step.Id).ToArray());
        Assert.Contains("Required by review", filtered.Steps[0].Reason);
        Assert.IsNotEmpty(Engine.Select(filtered, ["setup"]).Errors);
        Assert.IsFalse(Engine.Select(filtered, []).Steps.Any(s => s.Selected));
    }

    [TestMethod]
    public async Task InvalidLateStepBlocksEvenWhenFilterExcludesIt()
    {
        var bad = Step("same") with { Requires = ["later"], Include = ["../external"], WorkingDirectory = "missing-directory" };
        var input = new PipelineInput("pipeline", "digest", new(1, "example", [Step("same"), bad]));
        var plan = await Engine.PlanAsync(input, Source, StepType.Agentic, default);
        Assert.IsGreaterThanOrEqualTo(4, plan.Errors.Count, string.Join("\n", plan.Errors));
        Assert.IsEmpty(plan.Steps);
    }

    [TestMethod]
    public async Task DeterministicModeCannotLaunchAnAgenticPrerequisite()
    {
        var review = Step("review") with { Type = StepType.Agentic, Rules = typeof(PlanningTests).Assembly.Location,
            ResultFile = "review.json", Format = ResultFormat.Findings };
        var audit = Step("audit") with { Requires = ["review"] };
        var input = new PipelineInput("pipeline", "digest", new(1, "example", [review, audit, Step("build")]));

        var mixed = await Engine.PlanAsync(input, Source, null, default);
        var deterministic = await Engine.PlanAsync(input, Source, StepType.Deterministic, default);

        Assert.IsEmpty(mixed.Errors);
        Assert.IsTrue(mixed.Steps.All(s => s.Selected));
        var auditOnly = Engine.Select(deterministic, ["audit"]);
        Assert.IsTrue(auditOnly.Errors.Any(error => error.Contains("audit") && error.Contains("review")));
        var buildOnly = Engine.Select(deterministic, ["build"]);
        Assert.IsEmpty(buildOnly.Errors);
        CollectionAssert.AreEqual(new[] { "build" }, buildOnly.Steps.Where(s => s.Selected).Select(s => s.Step.Id).ToArray());
    }

    [TestMethod]
    public async Task TrailingNewlinesInArtifactNamesBlockPlanning()
    {
        var step = Step("build\n") with { ResultFile = "native.json\n", Format = ResultFormat.Json };
        var input = new PipelineInput("pipeline", "digest", new(1, "example", [step]));

        var plan = await Engine.PlanAsync(input, Source, null, default);

        Assert.IsTrue(plan.Errors.Any(error => error.Contains(".id:")));
        Assert.IsTrue(plan.Errors.Any(error => error.Contains(".resultFile:")));
        Assert.IsEmpty(plan.Steps);
    }

    [TestMethod]
    public void SelectedDependentIsNotRunAfterContinueFailure()
    {
        var failed = new StepResult("setup", "Setup", StepType.Deterministic, true, ExecutionStatus.Completed,
            Outcome.Failed, TimeSpan.Zero, 5, "Exit 5", []);
        var result = Engine.Skip(new(Step("dependent") with { Requires = ["setup"] }, true, "Selected"), [failed], null);
        Assert.IsNotNull(result);
        Assert.AreEqual(ExecutionStatus.NotRun, result.Execution);
        Assert.AreEqual(Outcome.Failed, Engine.Aggregate([failed, result], false, false));
        Assert.AreEqual(Outcome.NoChecks, Engine.Aggregate([], false, false));
    }
}
