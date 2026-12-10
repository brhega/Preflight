using System.CommandLine;
using Microsoft.Extensions.DependencyInjection;
using Preflight.Core.Composition;
using Preflight.Core.Manager.Pipeline.Interface;
using Preflight.Core.Access.Pipeline.Interface;

namespace Preflight.Cli;

internal static class Program
{
    public static async Task<int> Main(string[] args)
    {
        using var services = new ServiceCollection().AddPreflight().BuildServiceProvider();
        var manager = services.GetRequiredService<IPipelineManager>();
        var root = new RootCommand("Verify changes in an existing Git worktree.");
        foreach (var name in new[] { "run", "plan", "validate", "deterministic", "agentic" })
        {
            var command = new Command(name, name switch
            {
                "plan" => "Preview checks and recommendations.",
                "validate" => "Check the complete external definition.",
                _ => $"Execute the {name switch { "run" => "full", _ => name }} pipeline."
            });
            var config = new Option<string>("--config") { Required = true, Description = "Path to a trusted external pipeline JSON file." };
            var comparison = new Option<string?>("--base") { Description = "Local Git comparison ref." };
            var batch = new Option<bool>("--non-interactive") { Description = "Save results without prompts or opening a browser." };
            command.Options.Add(config);
            command.Options.Add(comparison);
            command.Options.Add(batch);
            command.SetAction(async (parse, token) =>
            {
                StepType? filter = name switch { "agentic" => StepType.Agentic, "deterministic" => StepType.Deterministic, _ => null };
                var request = new PipelineRequest(parse.GetRequiredValue(config), Environment.CurrentDirectory, parse.GetValue(comparison), filter);
                return await RunCommand.Execute(manager, request, name, parse.GetValue(batch), token);
            });
            root.Subcommands.Add(command);
        }
        var results = new Command("results", "Locate stored runs and reopen reports.");
        var list = new Option<bool>("--list") { Description = "List all runs for this repository, or all repositories outside Git." };
        var id = new Option<Guid?>("--run") { Description = "Find an exact run ID from any directory." };
        var open = new Option<bool>("--open") { Description = "Open the saved report." };
        results.Options.Add(list);
        results.Options.Add(id);
        results.Options.Add(open);
        results.SetAction(async (parse, token) =>
        {
            var rows = await manager.HistoryAsync(Environment.CurrentDirectory, parse.GetValue(id), latestOnly: !parse.GetValue(list), token: token);
            if (rows.Count == 0) { Console.Error.WriteLine("No matching run history."); return 2; }
            if (parse.GetValue(list) || rows.Count > 1)
                foreach (var row in rows) Console.WriteLine($"{row.Location.Id}  {row.Started:u}  {row.Pipeline}  {row.Outcome}");
            else RunCommand.Print(rows[0]);
            if (parse.GetValue(open) && !RunCommand.Open(rows[0].Location)) return 2;
            return 0;
        });
        root.Subcommands.Add(results);
        var docs = new Command("docs", "Read the guide shipped with this version.");
        var topic = new Argument<string?>("topic") { Arity = ArgumentArity.ZeroOrOne };
        docs.Arguments.Add(topic);
        docs.SetAction(parse =>
        {
            var key = parse.GetValue(topic) ?? "index";
            var folder = Path.Combine(AppContext.BaseDirectory, "Guide");
            var file = Directory.EnumerateFiles(folder, "*.md").FirstOrDefault(p => Path.GetFileNameWithoutExtension(p) == key);
            if (file == null) { Console.Error.WriteLine("Unknown topic. Use preflight docs to list topics."); return 2; }
            Console.WriteLine(File.ReadAllText(file));
            return 0;
        });
        root.Subcommands.Add(docs);
        // The full run is also the default when invoked directly with a configuration.
        if (args.Length > 0 && args[0] is "--config" or "--base" or "--non-interactive") args = ["run", .. args];
        try
        {
            var parsed = root.Parse(args);
            var exitCode = await parsed.InvokeAsync(new InvocationConfiguration
            {
                EnableDefaultExceptionHandler = false,
                ProcessTerminationTimeout = TimeSpan.FromMinutes(1)
            });
            return parsed.Errors.Count == 0 ? exitCode : 2;
        }
        catch (OperationCanceledException) { Console.Error.WriteLine("Cancelled."); return 130; }
        catch (Exception ex) { Console.Error.WriteLine(ex.Message); return 2; }
    }
}
