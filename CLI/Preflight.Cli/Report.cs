using Preflight.Core.Access.Pipeline.Interface;
using Preflight.Core.Access.Run.Interface;
using System.Net;
using System.Text;

namespace Preflight.Cli;

internal static class Report
{
    public static async Task WriteAsync(RunResult run)
    {
        var temp = run.Location.Report + ".tmp";
        await WriteContentAsync(run, temp);
        File.Move(temp, run.Location.Report);
    }

    private static async Task WriteContentAsync(RunResult run, string path)
    {
        static string H(object? value) => WebUtility.HtmlEncode(value?.ToString() ?? "");
        var html = new StringBuilder("""
            <!doctype html><html lang="en"><head><meta charset="utf-8">
            <meta name="viewport" content="width=device-width, initial-scale=1">
            <meta http-equiv="Content-Security-Policy" content="default-src 'none'; style-src 'unsafe-inline'; base-uri 'none'">
            <title>Preflight verification report</title><style>
            :root{color-scheme:light;font:16px/1.55 system-ui,sans-serif;color:#24211e;background:#faf8f5}
            body{max-width:66rem;margin:auto;padding:clamp(1rem,4vw,3rem)}h1,h2,h3{line-height:1.2}
            header{border-top:5px solid #ae4b1b;padding:1rem 0} h1{font-size:clamp(2rem,6vw,4rem);margin:.3em 0}
            section,details{background:white;border:1px solid #d9d2c8;border-radius:.45rem;margin:.75rem 0;padding:1rem}
            summary{cursor:pointer;font-weight:650} dl{display:grid;grid-template-columns: minmax(7rem,auto) 1fr;gap:.35em 1em}
            dd{margin:0} dd,code,p,a{overflow-wrap:anywhere} dt,small{color:#59534d}
            article{border-left:3px solid #b65321;padding:0 1rem;margin:1rem 0}
            a{color:#8b390f} .Passed{color:#176445}.Failed,.Error,.TimedOut{color:#a42b20}
            .Findings,.Stale,.Cancelled{color:#834500}nav a{margin-right:1rem}
            pre{background:#f6f3ef;padding:.75rem;white-space:pre-wrap;overflow-wrap:anywhere}
            .output pre{max-height:28rem;overflow:auto}
            @media(max-width:36rem){dl{display:block}dd{margin-bottom:.55rem}}
            </style></head><body>
            """);
        await using var writer = new StreamWriter(path);

        void Field(string name, object? value)
        {
            if (value != null) html.Append($"<dt>{H(name)}</dt><dd>{H(value)}</dd>");
        }
        string? EvidenceUrl(string? path)
        {
            if (path == null || !File.Exists(path)) return null;
            var relative = Path.GetRelativePath(run.Location.Folder, path);
            if (Path.IsPathRooted(relative) || relative.StartsWith("..", StringComparison.Ordinal)) return null;
            return string.Join("/", relative.Split(Path.DirectorySeparatorChar).Select(Uri.EscapeDataString));
        }
        void Link(string label, string? path)
        {
            if (EvidenceUrl(path) is { } url) html.Append($"<a href=\"{H(url)}\">{H(label)}</a>");
        }
        async Task FlushAsync()
        {
            await writer.WriteAsync(html.ToString());
            html.Clear();
        }
        html.Append($"<header><small>Preflight · {H(run.Pipeline)}</small><h1 class=\"{run.Outcome}\">{run.Outcome}</h1>");
        html.Append($"<p>{run.Steps.Count(s => s.Outcome == Outcome.Passed)} passed · {run.FindingCount} findings · {run.Steps.Count(s => s.Outcome == Outcome.Failed)} failed · {run.Steps.Count(s => s.Execution is ExecutionStatus.Skipped or ExecutionStatus.NotRun)} skipped or not run</p>");
        if (run.StateWarning != null) html.Append($"<p>{H(run.StateWarning)}</p>");
        html.Append("<nav>"); Link("Run JSON", run.Location.Json); html.Append("</nav></header><section><h2>Evaluated source</h2><dl>");
        Field("Worktree", run.Source.Worktree); Field("Branch", run.Source.Branch ?? "Detached HEAD"); Field("HEAD", run.Source.Head);
        Field("Comparison", run.Source.Base ?? "All checks"); Field("Target", run.Source.Target); Field("Merge base", run.Source.MergeBase);
        Field("Local edits", run.Source.LocalPaths.Count == 0 ? "Clean" : string.Join(", ", run.Source.LocalPaths));
        Field("Changed paths", string.Join(", ", run.Source.ChangedPaths)); Field("Source fingerprint", run.Source.Fingerprint);
        Field("Configuration", run.Configuration); Field("Definition fingerprint", run.DefinitionFingerprint);
        Field("Run", run.Location.Id); Field("Started", run.Started.ToString("u")); Field("Finished", run.Finished.ToString("u"));
        Field("Duration", (run.Finished-run.Started).ToString("g"));
        html.Append("</dl></section><h2>Checks</h2>");
        foreach (var step in run.Steps)
        {
            html.Append($"<details{(step.Outcome is Outcome.Failed or Outcome.Findings ? " open" : "")}><summary>{H(step.Name)} · <span class=\"{step.Outcome}\">{step.Execution} / {step.Outcome}</span></summary><dl>");
            Field("Step", step.Id); Field("Type", step.Type); Field("Selected", step.Selected); Field("Duration", step.Duration.ToString("g"));
            Field("Command result", step.ExitCode switch
            {
                0 => "The tool reported success (exit code 0).",
                int code => $"The tool reported a failure (exit code {code}). Check its output for the cause.",
                _ => null
            });
            Field("Reason", step.Reason);
            if (step.Command is { } command)
            {
                html.Append($"<dt>Command</dt><dd><code>{H(DisplayCommand(command))}</code></dd>");
                Field("Working directory", command.WorkingDirectory);
            }
            html.Append("</dl><nav>"); Link("Step JSON", run.Location.StepFile(step.Id));
            Link("Standard error", step.Stderr); Link("Tool result", step.Evidence); html.Append("</nav>");
            if (step.Command is { } invocation)
            {
                html.Append("<details><summary>Invocation details</summary><dl>");
                Field("Executable", invocation.Executable);
                if (invocation.Arguments.Count > 0)
                {
                    html.Append("<dt>Arguments</dt><dd><pre>");
                    html.Append(H(string.Join("\n", invocation.Arguments.Select(argument =>
                        argument.Length == 0 ? "\"\"" : argument))));
                    html.Append("</pre></dd>");
                }
                html.Append("</dl></details>");
            }
            if (step.RulesText != null)
                html.Append($"<details><summary>Agent rules</summary><pre>{H(step.RulesText)}</pre></details>");
            if (step.Prompt != null)
                html.Append($"<details><summary>Agent prompt</summary><pre>{H(step.Prompt)}</pre></details>");
            else if (step.Type == StepType.Agentic && step.Command != null)
                html.Append("<p>The reviewer did not supply its assembled prompt.</p>");
            if (EvidenceUrl(step.Stdout) != null)
            {
                html.Append("<details class=\"output\"><summary>Standard output</summary><p>");
                Link("Open output file", step.Stdout);
                html.Append("</p><pre>");
                await FlushAsync();
                using var reader = File.OpenText(step.Stdout!);
                var buffer = new char[4096];
                var carried = 0;
                int read;
                while ((read = await reader.ReadAsync(buffer.AsMemory(carried))) != 0)
                {
                    var count = read + carried;
                    // Keep supplementary Unicode characters together across reads.
                    carried = char.IsHighSurrogate(buffer[count - 1]) ? 1 : 0;
                    await writer.WriteAsync(H(new string(buffer, 0, count - carried)));
                    if (carried > 0) buffer[0] = buffer[count - 1];
                }
                if (carried > 0) await writer.WriteAsync(H(new string(buffer, 0, carried)));
                html.Append("</pre></details>");
            }
            foreach (var group in step.Findings.GroupBy(f => f.Severity ?? "Unspecified"))
            {
                html.Append($"<h3>{H(group.Key)} findings</h3>");
                foreach (var finding in group)
                {
                    html.Append($"<article><p>{H(finding.Description)}</p><dl>");
                    Field("Source", finding.Line == null ? finding.File : $"{finding.File}:{finding.Line}");
                    Field("Rule", finding.RuleId); Field("Rule reference", finding.RuleReference);
                    Field("Rationale", finding.Rationale); Field("Recommendation", finding.Recommendation);
                    html.Append("</dl></article>");
                }
            }
            html.Append("</details>");
        }
        html.Append("</body></html>");
        await FlushAsync();
    }

    private static string DisplayCommand(StepCommand command)
    {
        var executable = Path.GetFileName(command.Executable);
        if (string.Equals(executable, "cmd.exe", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(executable, "cmd", StringComparison.OrdinalIgnoreCase))
        {
            for (var i = 0; i < command.Arguments.Count - 1; i++)
            {
                if (string.Equals(command.Arguments[i], "/c", StringComparison.OrdinalIgnoreCase))
                    return i + 2 == command.Arguments.Count
                        ? command.Arguments[i + 1]
                        : string.Join(" ", command.Arguments.Skip(i + 1).Select(DisplayArgument));
            }
        }

        return string.Join(" ", command.Arguments.Prepend(executable).Select(DisplayArgument));
    }

    private static string DisplayArgument(string argument) =>
        argument.Length == 0 || argument.Any(char.IsWhiteSpace) ? $"\"{argument}\"" : argument;
}
