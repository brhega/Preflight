namespace Preflight.Core.Access.Run.Interface;

public interface IRunAccess
{
    RunLocation Create(string repositoryKey);
    Task SaveAsync(RunLocation run, StepResult result);
    Task SaveAsync(RunResult result);
    Task<IReadOnlyList<RunResult>> HistoryAsync(string? repositoryKey, Guid? id, CancellationToken token);
}
