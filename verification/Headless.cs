#:property PublishAot=false
#:project ../Core/Preflight.Core.Composition/Preflight.Core.Composition.csproj
using Microsoft.Extensions.DependencyInjection;
using Preflight.Core.Access.Pipeline.Interface;
using Preflight.Core.Composition;
using Preflight.Core.Manager.Pipeline.Interface;

if (args.Length < 3)
{
    Console.Error.WriteLine("Headless.cs <pipeline> <worktree> <base> [full|deterministic|agentic] [observe] [select=id,id]");
    return 2;
}
using var services = new ServiceCollection().AddPreflight().BuildServiceProvider();
var manager = services.GetRequiredService<IPipelineManager>();
StepType? filter = args.ElementAtOrDefault(3) switch
{
    "deterministic" => StepType.Deterministic,
    "agentic" => StepType.Agentic,
    "full" or null => null,
    _ => throw new ArgumentException("Unknown filter")
};
var plan = await manager.PlanAsync(new(args[0], args[1], args[2], filter));
var selection = args.Skip(4).SingleOrDefault(arg => arg.StartsWith("select=", StringComparison.Ordinal));
if (selection != null) plan = manager.Select(plan, selection["select=".Length..].Split(','));
var seen = new HashSet<string>();
var gate = new object();
void Observe(PipelineEvent update)
{
    lock (gate)
    {
        if (update.Kind != "StepOutput" || seen.Add(update.StepId!))
            Console.WriteLine($"{DateTimeOffset.UtcNow:O} {update.Kind} {update.StepId} {update.Output?.Trim()}");
    }
}
var observer = args.Skip(4).Contains("observe") ? (Action<PipelineEvent>)Observe : null;
Console.WriteLine(observer == null ? "Headless run without a subscriber" : "Headless run with a subscriber");
var run = await manager.RunAsync(plan, observer);
foreach (var step in run.Steps)
    Console.WriteLine($"{step.Id} {step.Execution} {step.Outcome} {step.Findings.Count} findings");
Console.WriteLine($"{run.Outcome}\nJSON: {run.Location.Json}");
return run.Outcome switch
{
    Preflight.Core.Access.Run.Interface.Outcome.Passed => 0,
    Preflight.Core.Access.Run.Interface.Outcome.Findings => 1,
    _ => 2
};
