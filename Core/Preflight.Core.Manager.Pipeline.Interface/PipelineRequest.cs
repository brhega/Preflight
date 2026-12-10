using Preflight.Core.Access.Pipeline.Interface;

namespace Preflight.Core.Manager.Pipeline.Interface;

public sealed record PipelineRequest(string Configuration, string Directory, string? Base = null, StepType? Filter = null);
