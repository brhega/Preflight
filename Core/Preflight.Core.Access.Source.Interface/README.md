# Preflight.Core.Access.Source.Interface

ISourceAccess provides repository identity, revisions, changed paths and local state through SourceContext.

This contract uses the .NET base class library.

InspectAsync accepts a local directory and optional comparison ref and returns the worktree root, repository key, HEAD, target, merge base, local paths and source fingerprint. RepositoryKeyAsync returns null outside Git. Missing refs and unreadable source produce an error.

AC-03 and AC-10 cover these facts. The Engine uses them for recommendations.

Run `dotnet test Preflight.slnx` from the repository root. See [the verification ledger](../../verification/Acceptance.md) for installed-tool evidence.
