namespace Preflight.Core.Access.Source.Interface;

public sealed record SourceContext(
    string Worktree, string RepositoryKey, string? Branch, string Head,
    string? Base, string? Target, string? MergeBase, IReadOnlyList<string> ChangedPaths,
    IReadOnlyList<string> LocalPaths, string Fingerprint);
