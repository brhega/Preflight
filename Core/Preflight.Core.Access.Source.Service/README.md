# Preflight.Core.Access.Source.Service

SourceAccess queries local Git revisions, the common directory and tracked and untracked paths. Git errors block planning.

Project references include `Preflight.Core.Access.Source.Interface`.

Git supplies the common directory, merge base, tracked changes and nonignored untracked paths. Both sides of a rename take part in selection. The fingerprint includes revision, index changes, and local content and file type. Reading the worktree leaves refs and files under the caller's control.

Run WorktreeTests and the real Git cases in MV-05 and MV-20.

Run `dotnet test Preflight.slnx` from the repository root. See [the verification ledger](../../verification/Acceptance.md) for installed-tool evidence.
