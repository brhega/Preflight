#:property PublishAot=false
#:project ../Core/Preflight.Core.Composition/Preflight.Core.Composition.csproj
using Microsoft.Extensions.DependencyInjection;
using Preflight.Core.Access.Pipeline.Interface;
using Preflight.Core.Composition;
using Preflight.Core.Manager.Pipeline.Interface;

using var services = new ServiceCollection().AddPreflight().BuildServiceProvider();
var manager = services.GetRequiredService<IPipelineManager>();
var plan = await manager.PlanAsync(new(args[0], args[1], "HEAD~1", StepType.Agentic));
if (plan.Errors.Count != 0) throw new Exception(string.Join("\n", plan.Errors));
var invalid = manager.Select(plan, ["setup"]);
Console.WriteLine(string.Join("\n", invalid.Errors));
if (!invalid.Errors.Any(error => error.Contains("outside the execution mode"))) return 1;
try { await manager.RunAsync(invalid); }
catch (InvalidDataException error) { Console.WriteLine("Core rejected execution: " + error.Message); return 0; }
return 1;
