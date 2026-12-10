# Preflight.Core.UnitTests

Policy tests exercise Core validation, recommendations and outcomes with controlled inputs.

Project references include `Preflight.Core.Manager.Pipeline.Service`, `Preflight.Core.Engine.Execution.Service`.

PlanningTests cover recommendations, filtering, prerequisites, filename validation, and failure policy. PipelineManagerTests cancel after a step completes and verify the notifications and saved results. ArchitectureTests check project and UI package references. None of these tests starts pipeline commands. See AC-02, AC-03, AC-04, and AC-11.

Run `dotnet test Preflight.slnx` from the repository root. See [the verification ledger](../../verification/Acceptance.md) for installed-tool evidence.
