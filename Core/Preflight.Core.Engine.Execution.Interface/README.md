# Preflight.Core.Engine.Execution.Interface

IExecutionEngine validates definitions, recommends checks, classifies process results and aggregates outcomes. ExecutionPlan carries selections and reasons.

Project references include `Preflight.Core.Access.Pipeline.Interface`, `Preflight.Core.Access.Source.Interface`, `Preflight.Core.Access.Run.Interface`.

PlanAsync returns an ordered ExecutionPlan with selection reasons or validation errors. A structurally invalid definition has no steps. When a recommendation has a selection conflict, Select can apply a corrected set of IDs and include its required earlier steps. Skip returns an explicit unexecuted outcome for stopped work. ExecuteAsync returns a RunAccess-owned StepResult. Aggregate distinguishes clean, findings, failed, stale, empty and cancelled runs.

PlanningTests cover AC-02 through AC-04. Source and evidence come from their respective Access interfaces.

Run `dotnet test Preflight.slnx` from the repository root. See [the verification ledger](../../verification/Acceptance.md) for installed-tool evidence.
