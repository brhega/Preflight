using Microsoft.VisualStudio.TestTools.UnitTesting;
using Preflight.Cli;
using Preflight.Core.Access.Run.Interface;
using Preflight.Core.Access.Source.Interface;
using Preflight.Core.Engine.Execution.Interface;
using Preflight.Core.Manager.Pipeline.Interface;

namespace Preflight.Cli.UnitTests;

[TestClass]
public sealed class RunCommandTests
{
    [TestMethod]
    [DataRow(Outcome.Passed, 0)]
    [DataRow(Outcome.Findings, 1)]
    [DataRow(Outcome.Failed, 2)]
    [DataRow(Outcome.NoChecks, 2)]
    [DataRow(Outcome.Stale, 2)]
    [DataRow(Outcome.Cancelled, 130)]
    public async Task BatchRunWritesAReportAndReturnsTheCoreOutcome(Outcome outcome, int expectedExit)
    {
        var folder = Directory.CreateTempSubdirectory("Preflight CLI test ");
        var location = new RunLocation(Guid.NewGuid(), folder.FullName);
        try
        {
            var source = new SourceContext(folder.FullName, "repo", null, "head",
                null, null, null, [], [], "source");
            var plan = new ExecutionPlan(new("config.json", "identity", new(1, "Pipeline", [])), source, null, [], []);
            var now = DateTimeOffset.UtcNow;
            var result = new RunResult(1, location, "Pipeline", "config.json", "identity", source, now, now, outcome, null, []);
            var manager = new CompletedRun(plan, result);

            var exit = await RunCommand.Execute(manager, new("config.json", folder.FullName), "run", batch: true, default);

            Assert.AreEqual(expectedExit, exit);
            Assert.Contains($"<h1 class=\"{outcome}\">{outcome}</h1>", await File.ReadAllTextAsync(location.Report));
        }
        finally
        {
            File.Delete(location.Report);
            folder.Delete();
        }
    }

    [TestMethod]
    public void ExplicitOpenFailsForMissingReport()
    {
        var location = new RunLocation(Guid.NewGuid(), Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString()));
        Assert.IsFalse(RunCommand.Open(location));
    }

    private sealed class CompletedRun(ExecutionPlan plan, RunResult result) : IPipelineManager
    {
        public Task<ExecutionPlan> PlanAsync(PipelineRequest request, CancellationToken token = default) => Task.FromResult(plan);

        public Task<RunResult> RunAsync(ExecutionPlan confirmed, Action<PipelineEvent>? observe = null, CancellationToken token = default)
        {
            Assert.AreSame(plan, confirmed);
            Assert.IsNull(observe);
            return Task.FromResult(result);
        }

        public ExecutionPlan Select(ExecutionPlan plan, IReadOnlyList<string> ids) => throw new NotSupportedException();
        public Task<IReadOnlyList<string>> ValidateAsync(PipelineRequest request, CancellationToken token = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<RunResult>> HistoryAsync(string directory, Guid? id = null, bool latestOnly = false, CancellationToken token = default)
            => throw new NotSupportedException();
    }
}
