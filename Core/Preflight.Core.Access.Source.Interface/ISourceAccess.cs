namespace Preflight.Core.Access.Source.Interface;

public interface ISourceAccess
{
    Task<string?> RepositoryKeyAsync(string directory, CancellationToken token);
    Task<SourceContext> InspectAsync(string directory, string? comparison, CancellationToken token);
}
