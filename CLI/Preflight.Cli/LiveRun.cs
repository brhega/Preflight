using Preflight.Core.Manager.Pipeline.Interface;
using Preflight.Core.Engine.Execution.Interface;
using Preflight.Core.Access.Run.Interface;
using Spectre.Console;
using Spectre.Console.Rendering;
using System.Diagnostics;

namespace Preflight.Cli;

internal sealed class LiveRun(ExecutionPlan plan)
{
    private readonly Stopwatch elapsed = Stopwatch.StartNew();
    private readonly Dictionary<string, StepResult> results = new();
    private readonly object gate = new();
    private string? active;
    private string activity = "";
    private TimeSpan stepStart;

    public static async Task<RunResult> Execute(IPipelineManager manager, ExecutionPlan plan, CancellationToken token)
    {
        var display = new LiveRun(plan);
        return await AnsiConsole.Live(display.Render()).AutoClear(true).StartAsync(async context =>
        {
            var task = manager.RunAsync(plan, display.Observe, token);
            while (!task.IsCompleted)
            {
                context.UpdateTarget(display.Render());
                await Task.WhenAny(task, Task.Delay(250));
            }
            context.UpdateTarget(display.Render());
            return await task;
        });
    }

    private void Observe(PipelineEvent update)
    {
        lock (gate)
        {
            if (update.Kind == "StepStarted") { active = update.StepId; stepStart = elapsed.Elapsed; activity = ""; }
            if (update.Output != null) activity = string.Concat(update.Output.Where(c => !char.IsControl(c))).Trim();
            if (update.Result is { } result)
            {
                results[result.Id] = result;
                if (active == result.Id) active = null;
            }
        }
    }

    private IRenderable Render()
    {
        lock (gate)
        {
            var table = new Table().RoundedBorder().AddColumns("Check", "Status", "Time", "Detail");
            foreach (var item in plan.Steps)
            {
                results.TryGetValue(item.Step.Id, out var result);
                var running = active == item.Step.Id;
                var status = result?.Execution switch
                {
                    ExecutionStatus.Completed when result.Outcome == Outcome.Passed => "[green]✓ Passed[/]",
                    ExecutionStatus.Completed when result.Outcome == Outcome.Findings => $"[yellow]! {result.Findings.Count} {(result.Findings.Count == 1 ? "finding" : "findings")}[/]",
                    ExecutionStatus.Cancelled => "[yellow]× Cancelled[/]",
                    ExecutionStatus.TimedOut => "[red]× Timed out[/]",
                    ExecutionStatus.Skipped => "[grey]– Skipped[/]",
                    ExecutionStatus.NotRun => "[grey]– Not run[/]",
                    _ when result != null => "[red]× Failed[/]",
                    _ when running => "[blue]▶ Running[/]",
                    _ when !item.Selected => "[grey]– Skipped[/]",
                    _ => "[grey]· Waiting[/]"
                };
                var duration = result?.Duration ?? (running ? elapsed.Elapsed - stepStart : TimeSpan.Zero);
                table.AddRow(Markup.Escape(item.Step.Name), status, duration == TimeSpan.Zero ? "–" : $"{duration.TotalSeconds:F1}s",
                    Markup.Escape(result?.Reason ?? (item.Selected ? "" : item.Reason)));
            }
            int total = plan.Steps.Count(s => s.Selected);
            int done = results.Values.Count(r => r.Selected && r.Execution != ExecutionStatus.NotRun);
            var progress = new BarChart().WithMaxValue(Math.Max(1, total)).HideValues();
            progress.AddItem("Completed", done, Color.Green);
            var summary = new Text($"{done}/{total} completed · {results.Values.Count(r => r.Outcome == Outcome.Passed)} passed · {results.Values.Sum(r => r.Findings.Count)} findings · {elapsed.Elapsed:hh\\:mm\\:ss} elapsed");
            return total == 0 ? new Rows(summary, table) : new Rows(summary, progress, table, new Text(activity));
        }
    }
}
