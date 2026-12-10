using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Extensions.DependencyInjection;
using Preflight.Core.Composition;
using Preflight.Core.Manager.Pipeline.Interface;
using Preflight.Core.Engine.Execution.Interface;
using Preflight.Core.Access.Run.Interface;
using Preflight.Core.Access.Pipeline.Interface;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text.Json;

namespace Preflight.Core.IntegrationTests;

[TestClass]
public sealed class WorktreeTests
{
    private string directory = null!;
    private string configuration = null!;
    private ServiceProvider services = null!;
    private readonly List<RunResult> completedRuns = [];
    private IPipelineManager Manager => services.GetRequiredService<IPipelineManager>();
    public TestContext TestContext { get; set; } = null!;

    [TestInitialize]
    public void Prepare()
    {
        directory = Directory.CreateTempSubdirectory("Preflight integration ").FullName;
        Git("init", "-q");
        File.WriteAllText(Path.Combine(directory, "tracked file"), "original");
        Git("add", ".");
        Git("-c", "user.name=Test", "-c", "user.email=test@example.invalid", "commit", "-qm", "initial");
        configuration = Path.Combine(directory, ".git", "pipeline.json");
        services = new ServiceCollection().AddPreflight().BuildServiceProvider();
    }

    [TestCleanup]
    public void Cleanup()
    {
        services.Dispose();
        var target = Path.GetFullPath(directory);
        Assert.AreEqual(Path.TrimEndingDirectorySeparator(Path.GetTempPath()), Path.GetDirectoryName(target), OperatingSystem.IsWindows());
        Assert.StartsWith("Preflight integration ", Path.GetFileName(target));
        if (TestContext.CurrentTestOutcome == UnitTestOutcome.Passed)
        {
            var root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Preflight", "Runs");
            foreach (var run in completedRuns)
            {
                Assert.AreEqual(target, Path.GetFullPath(run.Source.Worktree), OperatingSystem.IsWindows());
                var repo = Path.GetFullPath(Path.Combine(root, run.Source.RepositoryKey));
                Assert.AreEqual(root, Path.GetDirectoryName(repo));
                var folder = Path.Combine(repo, run.Location.Id.ToString());
                Assert.AreEqual(folder, Path.GetFullPath(run.Location.Folder));
                Directory.Delete(folder, recursive: true);
                if (!Directory.EnumerateFileSystemEntries(repo).Any()) Directory.Delete(repo);
            }
        }
        foreach (var file in Directory.EnumerateFiles(target, "*", SearchOption.AllDirectories)) File.SetAttributes(file, FileAttributes.Normal);
        Directory.Delete(target, true);
    }

    private async Task<RunResult> Run(ExecutionPlan plan, Action<PipelineEvent>? observe = null)
    {
        var result = await Manager.RunAsync(plan, observe);
        completedRuns.Add(result);
        return result;
    }

    private void Git(params string[] args)
    {
        var start = new ProcessStartInfo("git") { WorkingDirectory = directory, UseShellExecute = false };
        foreach (var arg in args) start.ArgumentList.Add(arg);
        using var process = Process.Start(start)!;
        process.WaitForExit();
        Assert.AreEqual(0, process.ExitCode);
    }

    private async Task<ExecutionPlan> Plan(params object[] steps)
    {
        await File.WriteAllTextAsync(configuration, JsonSerializer.Serialize(new { version = 1, name = "Integration", steps }));
        return await Manager.PlanAsync(new(configuration, directory, "HEAD"));
    }

    private static object Command(string id, string code, string failure = "stop", int timeout = 60)
        => new { id, name = id, executable = "pwsh", type = "deterministic", arguments = new[] { "-NoProfile", "-Command", code },
            onFailure = failure, timeoutSeconds = timeout };

    [TestMethod]
    public async Task HeadlessAndThrowingObserverPreserveFailureLogsAndUniqueHistory()
    {
        var plan = await Plan(Command("bad", "[Console]::Error.WriteLine('diagnostic'); exit 9", "continue"),
            Command("next", "[Console]::WriteLine('ran next')"));
        var first = await Run(plan);
        var events = new ConcurrentQueue<string>();
        var second = await Run(plan, ev => { events.Enqueue(ev.Kind); throw new InvalidOperationException("Observer unavailable"); });
        Assert.AreEqual(Outcome.Failed, first.Outcome);
        Assert.AreEqual(first.Outcome, second.Outcome);
        Assert.AreNotEqual(first.Location.Id, second.Location.Id);
        Assert.AreEqual(9, first.Steps[0].ExitCode);
        Assert.AreEqual(Outcome.Passed, first.Steps[1].Outcome);
        Assert.Contains("diagnostic", await File.ReadAllTextAsync(first.Steps[0].Stderr!));
        Assert.Contains("StepOutput", events);
        Assert.AreEqual("PipelineCompleted", events.Last());
        Assert.IsTrue(File.Exists(second.Location.StepFile("bad")));
        Assert.IsTrue(File.Exists(second.Location.Json));
        var exact = await Manager.HistoryAsync(Path.GetTempPath(), second.Location.Id);
        Assert.AreEqual(second.Location.Id, exact.Single().Location.Id);
    }

    [TestMethod]
    public async Task SourceChangeAfterSelectionIsRejectedEvenForMissingFileMarker()
    {
        var file = Path.Combine(directory, "tracked file");
        File.Delete(file);
        var plan = await Plan(Command("check", "exit 0"));
        await File.WriteAllTextAsync(file, "missing");
        await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => Run(plan));
    }

    [TestMethod]
    public async Task ConfirmedIndependentCheckRunsAfterAnInvalidRecommendation()
    {
        var review = new { id = "review", name = "Review", type = "agentic", rules = Path.Combine(directory, "tracked file"),
            executable = "pwsh", resultFile = "review.json", format = "findings" };
        var audit = new { id = "audit", name = "Audit", type = "deterministic", executable = "pwsh", requires = new[] { "review" } };
        object[] steps = [review, audit, Command("build", "git rev-parse --is-inside-work-tree; exit $LASTEXITCODE")];
        await File.WriteAllTextAsync(configuration, JsonSerializer.Serialize(new { version = 1, name = "Selection", steps }));
        var recommended = await Manager.PlanAsync(new(configuration, directory, "HEAD", StepType.Deterministic));
        Assert.IsNotEmpty(recommended.Errors);
        await Assert.ThrowsExactlyAsync<InvalidDataException>(() => Run(recommended));

        var confirmed = Manager.Select(recommended, ["build"]);
        var result = await Run(confirmed);

        Assert.AreEqual(Outcome.Passed, result.Outcome);
        CollectionAssert.AreEqual(new[] { "build" }, result.Steps.Where(s => s.Selected).Select(s => s.Id).ToArray());
        Assert.AreEqual("true", (await File.ReadAllTextAsync(result.Steps.Single(s => s.Selected).Stdout!)).Trim());
    }

    [TestMethod]
    public async Task AgentCannotPassWithoutFreshValidFindings()
    {
        var rules = Path.Combine(directory, ".git", "review.md");
        await File.WriteAllTextAsync(rules, "Check actual changes.");
        object Review(string script) => new { id = "review", name = "Review", type = "agentic", rules,
            executable = "pwsh", arguments = new[] { "-NoProfile", "-CommandWithArgs", script, "{result}" },
            resultFile = "raw.json", format = "findings" };
        var first = await Run(await Plan(Review("""[IO.File]::WriteAllText($args[0], '{"findings":[{"description":"check the boundary"}],"prompt":"Review the diff."}')""")));
        Assert.AreEqual(Outcome.Findings, first.Outcome);
        var reviewed = first.Steps.Single();
        Assert.AreEqual("Check actual changes.", reviewed.RulesText);
        Assert.AreEqual("Review the diff.", reviewed.Prompt);
        Assert.AreEqual(reviewed.Evidence, reviewed.Command!.Arguments[^1]);
        Assert.AreEqual(first.Source.Worktree, reviewed.Command.WorkingDirectory);
        var incomplete = await Run(await Plan(Review("""[IO.File]::WriteAllText($args[0], '{"findings":[],"reviewCompleted":false}')""")));
        Assert.AreEqual(Outcome.Failed, incomplete.Outcome);
        Assert.Contains("did not complete", incomplete.Steps[0].Reason!);
        Assert.IsTrue(File.Exists(incomplete.Steps[0].Evidence));
        var second = await Run(await Plan(Review("exit 0")));
        Assert.AreEqual(Outcome.Failed, second.Outcome);
        Assert.Contains("missing", second.Steps[0].Reason!);
        Assert.IsNull(second.Steps[0].Evidence);
    }

    [TestMethod]
    [DoNotParallelize]
    public async Task InheritedGitWorktreeCannotRedirectPlanningOrTheExecutedCommand()
    {
        var previous = Environment.GetEnvironmentVariable("GIT_WORK_TREE");
        var other = Directory.CreateDirectory(Path.Combine(directory, ".git", "other-worktree")).FullName;
        try
        {
            Environment.SetEnvironmentVariable("GIT_WORK_TREE", other);
            var plan = await Plan(Command("identify", "git rev-parse --show-toplevel; exit $LASTEXITCODE"));
            var result = await Run(plan);

            Assert.AreEqual(Path.GetFullPath(directory), plan.Source.Worktree, OperatingSystem.IsWindows());
            Assert.AreEqual(Outcome.Passed, result.Outcome);
            var reported = await File.ReadAllTextAsync(result.Steps.Single().Stdout!);
            Assert.AreEqual(Path.GetFullPath(directory), Path.GetFullPath(reported.Trim()), OperatingSystem.IsWindows());
        }
        finally
        {
            Environment.SetEnvironmentVariable("GIT_WORK_TREE", previous);
        }
    }

    [TestMethod]
    public async Task RestoringSourceLaterCannotMakeEarlierEvidenceCurrent()
    {
        var plan = await Plan(Command("change", "[IO.File]::WriteAllText('tracked file', 'different')"),
            Command("restore", "[IO.File]::WriteAllText('tracked file', 'original')"));
        var result = await Run(plan);
        Assert.AreEqual(Outcome.Stale, result.Outcome);
        Assert.IsNotNull(result.StateWarning);
    }

    [TestMethod]
    public async Task SchemaConstAndInvalidPatternAreEnforced()
    {
        var schema = Path.Combine(directory, ".git", "schema.json");
        await File.WriteAllTextAsync(schema, """{"type":"object","properties":{"status":{"const":"passed"}},"required":["status"]}""");
        var check = new { id = "schema", name = "Expected status", type = "deterministic", executable = "pwsh", schema,
            format = "json", resultFile = "native.json", arguments = new[] { "-NoProfile", "-CommandWithArgs",
                """[IO.File]::WriteAllText($args[0], '{"status":"failed"}')""", "{result}" } };
        var result = await Run(await Plan(check));
        Assert.AreEqual(Outcome.Failed, result.Outcome);
        Assert.Contains("const", result.Steps[0].Reason!);
        await File.WriteAllTextAsync(schema, """{"type":"string","pattern":"["}""");
        Assert.IsNotEmpty((await Plan(check)).Errors);
    }

    [TestMethod]
    [DataRow("""{"$ref":"#/$defs/missing","$defs":{}}""", false)]
    [DataRow("""{"$dynamicRef":"#missing"}""", false)]
    [DataRow("""{"$dynamicAnchor":"node","type":"object","properties":{"child":{"$dynamicRef":"#node"}}}""", true)]
    [DataRow("""{"$id":"file:///C:/schemas/check.json","$dynamicAnchor":"node","properties":{"child":{"$dynamicRef":"file:///c:/schemas/check.json#node"}}}""", true)]
    [DataRow("""{"$id":"file:///C:/schemas/check.json","$dynamicAnchor":"node","properties":{"child":{"$dynamicRef":"file:///C:/schemas/check.json#Node"}}}""", false)]
    public async Task LocalSchemaReferencesAreCheckedAcrossTheWholeDefinition(string definition, bool valid)
    {
        if (!OperatingSystem.IsWindows() && definition.Contains("file:///"))
            Assert.Inconclusive("Drive-letter URI cases require Windows.");
        var schema = Path.Combine(directory, ".git", "schema.json");
        await File.WriteAllTextAsync(schema, definition);
        var late = new { id = "late", name = "Late schema check", type = "deterministic", executable = "pwsh",
            schema, format = "json", resultFile = "native.json", include = new[] { "absent/**" } };

        var plan = await Plan(Command("earlier", "exit 0"), late);

        if (valid) Assert.IsEmpty(plan.Errors, string.Join(Environment.NewLine, plan.Errors));
        else Assert.IsTrue(plan.Errors.Any(error => error.Contains("late.schema")), string.Join(Environment.NewLine, plan.Errors));
    }

    [TestMethod]
    public async Task TimeoutCleansOrphanAndStopsLaterCheck()
    {
        if (!OperatingSystem.IsWindows()) Assert.Inconclusive("Windows process job test.");
        var pidFile = Path.Combine(directory, ".git", "child.pid");
        var script = "$p=Start-Process pwsh -NoNewWindow -PassThru -ArgumentList '-NoProfile -Command Start-Sleep 60'; "
            + "[IO.File]::WriteAllText('" + pidFile.Replace("'", "''") + "', [string]$p.Id)";
        var plan = await Plan(Command("launcher", script, timeout: 5), Command("later", "exit 0"));
        var run = await Run(plan);
        Assert.AreEqual(ExecutionStatus.TimedOut, run.Steps[0].Execution);
        Assert.AreEqual(ExecutionStatus.NotRun, run.Steps[1].Execution);
        var pid = int.Parse(await File.ReadAllTextAsync(pidFile));
        try { using var child = Process.GetProcessById(pid); Assert.IsTrue(child.WaitForExit(5000), "Descendant survived timeout."); }
        catch (ArgumentException) { /* Process exited before lookup. */ }
    }
}
