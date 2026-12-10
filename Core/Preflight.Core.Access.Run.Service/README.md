# Preflight.Core.Access.Run.Service

RunAccess allocates a unique folder under local application data. It writes step and run JSON and reads completed records for history queries.

Project references include `Preflight.Core.Access.Run.Interface`.

RunAccess uses the operating system's local application data directory. It probes the new run directory and each evidence subdirectory before the Manager starts a command. Each JSON write completes through a temporary file and rename. History reads finalized JSON files and reports malformed records.

MV-18 covers a denied write and subsequent recovery. MV-20 checks the same files after worktree removal. The CLI owns HTML.

Run `dotnet test Preflight.slnx` from the repository root. See [the verification ledger](../../verification/Acceptance.md) for installed-tool evidence.
