using Preflight.Core.Access.Pipeline.Interface;
using Preflight.Core.Access.Pipeline.Service;
using Preflight.Core.Access.Source.Interface;
using Preflight.Core.Access.Source.Service;
using Preflight.Core.Access.Run.Interface;
using Preflight.Core.Access.Run.Service;
using Preflight.Core.Engine.Execution.Interface;
using Preflight.Core.Engine.Execution.Service;
using Preflight.Core.Manager.Pipeline.Interface;
using Preflight.Core.Manager.Pipeline.Service;
using Microsoft.Extensions.DependencyInjection;

namespace Preflight.Core.Composition;

public static class Registration
{
    public static IServiceCollection AddPreflight(this IServiceCollection services)
        => services.AddTransient<IPipelineAccess, PipelineAccess>()
            .AddTransient<ISourceAccess, SourceAccess>()
            .AddTransient<IRunAccess, RunAccess>()
            .AddTransient<IExecutionEngine, ExecutionEngine>()
            .AddTransient<IPipelineManager, PipelineManager>();
}
