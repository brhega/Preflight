using System.ComponentModel;
using System.Diagnostics;
using Preflight.Core.Manager.Pipeline.Interface;
using Preflight.Core.Engine.Execution.Interface;
using Preflight.Core.Access.Run.Interface;
using Spectre.Console;

namespace Preflight.Cli;

internal static class RunCommand
{
    public static async Task<int> Execute(IPipelineManager manager, PipelineRequest request, string command, bool batch, CancellationToken token)
    {
        var plan = await manager.PlanAsync(request, token);
        var interactive = !batch && !Console.IsInputRedirected && !Console.IsOutputRedirected && AnsiConsole.Profile.Capabilities.Interactive;
        if (plan.Errors.Count > 0)
        {
            Console.Error.WriteLine(string.Join(Environment.NewLine, plan.Errors));
            if (!interactive || plan.Steps.Count == 0 || command is "plan" or "validate") return 2;
        }
        if (command == "validate") { Console.WriteLine("Definition is valid."); return 0; }
        if (command == "plan" || interactive) PrintPlan(plan);
        if (command == "plan") return 0;
        if (interactive)
        {
            var choices = plan.Steps.Where(s => plan.Filter == null || s.Step.Type == plan.Filter).ToArray();
            if (choices.Length > 0)
            {
                var prompt = new MultiSelectionPrompt<PlannedStep>().Title("Select checks").NotRequired()
                    .UseConverter(s => Markup.Escape(s.Step.Name + " · " + s.Reason)).AddChoices(choices);
                foreach (var choice in choices.Where(s => s.Selected)) prompt.Select(choice);
                var selected = await prompt.ShowAsync(AnsiConsole.Console, token);
                plan = manager.Select(plan, selected.Select(s => s.Step.Id).ToArray());
                if (plan.Errors.Count > 0) { Console.Error.WriteLine(string.Join(Environment.NewLine, plan.Errors)); return 2; }
            }
            PrintPlan(plan);
            var confirm = new ConfirmationPrompt($"Run {plan.Steps.Count(s => s.Selected)} of {plan.Steps.Count} checks?") { DefaultValue = true };
            if (!await confirm.ShowAsync(AnsiConsole.Console, token)) { Console.WriteLine("Selection cancelled."); return 130; }
        }
        var result = interactive ? await LiveRun.Execute(manager, plan, token) : await manager.RunAsync(plan, token: token);
        try { await Report.WriteAsync(result); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine($"Could not save HTML report: {ex.Message}\nJSON: {result.Location.Json}");
            return 2;
        }
        Print(result);
        if (interactive) Open(result.Location);
        return result.Outcome switch { Outcome.Passed => 0, Outcome.Findings => 1, Outcome.Cancelled => 130, _ => 2 };
    }

    private static void PrintPlan(ExecutionPlan plan)
    {
        var source = plan.Source;
        Console.WriteLine($"{plan.Input.Definition.Name}  {source.Worktree}\nHEAD {source.Head}  Base {source.Base ?? "(none)"}  Merge base {source.MergeBase ?? "(none)"}");
        foreach (var path in source.ChangedPaths) Console.WriteLine("  " + path);
        foreach (var item in plan.Steps)
            Console.WriteLine($"[{(item.Selected ? "x" : " ")}] {item.Step.Name} ({item.Step.Id}) · {item.Reason}");
    }

    internal static void Print(RunResult result)
    {
        var run = result.Location;
        Console.WriteLine($"{result.Outcome}\nRun: {run.Id}\nFolder: {run.Folder}\nJSON: {run.Json}\nReport: {run.Report}");
        if (!File.Exists(run.Report)) Console.Error.WriteLine($"The saved HTML report is missing: {run.Report}");
        Console.WriteLine($"History: preflight results --list\nReopen: preflight results --run {run.Id} --open");
    }

    internal static bool Open(RunLocation run)
    {
        try
        {
            if (!File.Exists(run.Report)) throw new FileNotFoundException("Report is missing.", run.Report);
            using var launched = Process.Start(new ProcessStartInfo(run.Report) { UseShellExecute = true });
            return true;
        }
        catch (Exception ex) when (ex is Win32Exception or IOException or InvalidOperationException)
        {
            Console.Error.WriteLine($"Could not open {run.Report}: {ex.Message}\nRetry: preflight results --run {run.Id} --open");
            return false;
        }
    }
}
