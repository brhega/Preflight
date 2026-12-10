using Microsoft.VisualStudio.TestTools.UnitTesting;
using Preflight.Core.Access.Pipeline.Interface;
using Preflight.Core.Access.Run.Interface;
using Preflight.Cli;

namespace Preflight.Cli.UnitTests;

[TestClass]
public sealed class ReportTests
{
    [TestMethod]
    public async Task OfflineReportEncodesFindingsAndLinksOnlyToExistingEvidence()
    {
        var folder = Directory.CreateTempSubdirectory("Preflight report ").FullName;
        var location = new RunLocation(Guid.NewGuid(), folder);
        Directory.CreateDirectory(Path.Combine(folder, "logs"));
        var log = location.Log("review", "out");
        await File.WriteAllTextAsync(log, "<b>literal markup</b>");
        var step = new StepResult("review", "Review", StepType.Agentic, true, ExecutionStatus.Completed, Outcome.Findings,
            TimeSpan.FromSeconds(2), 0, null, [new("<script>alert(1)</script>", "warning", "app.cs", 3)], log)
        {
            Command = new("review-tool", ["<diff>", ""], folder),
            RulesText = "<rules>",
            Prompt = "Review <diff>."
        };
        var failed = new StepResult("build", "Build", StepType.Deterministic, true, ExecutionStatus.Completed, Outcome.Failed,
            TimeSpan.FromSeconds(2), 9, null, []) { Command = new("cmd.exe", ["/d", "/c", "npm", "run", "lint"], folder) };
        var tests = failed with { Id = "tests", Name = "Tests", Command = new("cmd.exe", ["/d", "/C", "npm test"], folder) };
        var now = DateTimeOffset.UtcNow;
        var run = new RunResult(1, location, "Sample", "config.json", "123", new(folder, "key", null, "head", null, null, null, [], [], "abc"),
            now, now.AddSeconds(2), Outcome.Failed, null, [step, failed, tests]);
        try
        {
            await Report.WriteAsync(run);
            var html = await File.ReadAllTextAsync(location.Report);
            Assert.Contains("&lt;script&gt;alert(1)&lt;/script&gt;", html);
            Assert.DoesNotContain("<script>", html);
            Assert.Contains("href=\"logs/review.out.txt\"", html);
            Assert.Contains("<details class=\"output\"><summary>Standard output</summary>", html);
            Assert.Contains("<pre>&lt;b&gt;literal markup&lt;/b&gt;</pre>", html);
            Assert.Contains("<details><summary>Agent rules</summary><pre>&lt;rules&gt;</pre>", html);
            Assert.Contains("<details><summary>Agent prompt</summary><pre>Review &lt;diff&gt;.</pre>", html);
            Assert.Contains("<dt>Command</dt><dd><code>review-tool &lt;diff&gt; &quot;&quot;</code>", html);
            Assert.Contains("<dt>Command</dt><dd><code>npm run lint</code>", html);
            Assert.Contains("<dt>Command</dt><dd><code>npm test</code>", html);
            Assert.Contains("<details><summary>Invocation details</summary><dl><dt>Executable</dt><dd>cmd.exe</dd>", html);
            Assert.Contains("&lt;diff&gt;\n&quot;&quot;", html);
            Assert.Contains("The tool reported success (exit code 0).", html);
            Assert.Contains("The tool reported a failure (exit code 9). Check its output for the cause.", html);
            Assert.DoesNotContain("href=\"result.json\"", html);
            Assert.Contains("app.cs:3", html);
        }
        finally
        {
            File.Delete(location.Report);
            File.Delete(log);
            Directory.Delete(Path.GetDirectoryName(log)!);
            Directory.Delete(folder);
        }
    }
}
