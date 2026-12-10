# Preflight.Core.IntegrationTests

Integration tests use real Git repositories, files and processes through Core composition.

Project references include `Preflight.Core.Composition`.

WorktreeTests create disposable Git repositories and invoke the public Manager with the real service registrations. They execute subprocesses, read logs, exercise schema constraints, and look up actual result records in local application data. Each passing test removes its own run folders. Failed tests retain their evidence. MV-01 through MV-24 cover installed-tool behavior against existing applications.

Run `dotnet test Preflight.slnx` from the repository root. See [the verification ledger](../../verification/Acceptance.md) for installed-tool evidence.
