# Preflight.Core.Manager.Pipeline.Service

PipelineManager coordinates definition loading, source inspection, planning, evidence allocation and finalization. Observers receive outcomes after each step.

Project references include `Preflight.Core.Manager.Pipeline.Interface`.

PipelineManager reads the definition and source, asks the Engine to plan, and checks both fingerprints again when executing a confirmed plan. It allocates evidence before the first command, persists every step and finalizes runs after failure or cancellation. A source change observed at a step boundary stays recorded even if later commands restore the original file.

WorktreeTests exercise execution with and without an observer. The Engine owns command execution and verification outcomes. RunAccess owns durable writes.

Run `dotnet test Preflight.slnx` from the repository root. See [the verification ledger](../../verification/Acceptance.md) for installed-tool evidence.
