# Preflight.Core.Access.Run.Interface

IRunAccess allocates run folders and persists RunResult, StepResult and Finding. Consumers use run IDs to retrieve history.

Project references include `Preflight.Core.Access.Source.Interface`, `Preflight.Core.Access.Pipeline.Interface`.

Create accepts the stable repository key and returns a unique RunLocation. SaveAsync persists normalized step records or the consolidated RunResult. HistoryAsync retrieves matching records, newest first. StepResult distinguishes process execution from verification outcome. Findings carry source and rule information under the originating step.

Read failures identify damaged records. Storage failures propagate to the caller. AC-08 and AC-18 define the evidence requirements.

Run `dotnet test Preflight.slnx` from the repository root. See [the verification ledger](../../verification/Acceptance.md) for installed-tool evidence.
