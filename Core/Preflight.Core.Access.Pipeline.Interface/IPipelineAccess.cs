namespace Preflight.Core.Access.Pipeline.Interface;

public interface IPipelineAccess
{
    Task<PipelineInput> ReadAsync(string path, CancellationToken token);
}
