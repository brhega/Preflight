# Preflight.Core.Composition

AddPreflight registers the five services for dependency injection. Hosts resolve IPipelineManager from their service provider.

Project references include `Preflight.Core.Manager.Pipeline.Service`, `Preflight.Core.Engine.Execution.Service`, `Preflight.Core.Access.Source.Service`, `Preflight.Core.Access.Pipeline.Service`, `Preflight.Core.Access.Run.Service`.

Build a ServiceCollection, call AddPreflight and resolve IPipelineManager. Registrations use transient services. Run state belongs to a single RunAsync call. Dispose the service provider when the host exits.

WorktreeTests use these registrations to exercise headless execution for AC-11.

Run `dotnet test Preflight.slnx` from the repository root. See [the verification ledger](../../verification/Acceptance.md) for installed-tool evidence.
