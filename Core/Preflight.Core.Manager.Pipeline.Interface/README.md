# Preflight.Core.Manager.Pipeline.Interface

IPipelineManager exposes validation, planning, execution and history. A host can pass an optional callback to observe lifecycle events.

Project references include `Preflight.Core.Engine.Execution.Interface`.

Create a PipelineRequest with a trusted configuration path and target worktree. Call PlanAsync, optionally call Select, then pass the confirmed plan to RunAsync. A per-run Action<PipelineEvent> can observe progress. RunResult is authoritative when the observer is absent or unavailable. HistoryAsync supports latest, list and ID retrieval.

AC-11 covers headless invocation. The executable verification/Headless.cs exercises the same public contract.

Run `dotnet test Preflight.slnx` from the repository root. See [the verification ledger](../../verification/Acceptance.md) for installed-tool evidence.
