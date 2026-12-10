# Preflight.Core.Engine.Execution.Service

ExecutionEngine matches changed paths, checks prerequisites and runs trusted commands sequentially under manager control. It classifies findings separately from command failures.

Project references include `Preflight.Core.Engine.Execution.Interface`.

ExecutionEngine applies case-sensitive file globs and executes commands using discrete arguments. CommandExecution captures stdout and stderr concurrently and closes standard input. A timeout or cancellation terminates the process tree. Windows job objects track descendants whose launcher exits. ReviewSchema validates the tool's JSON before a review can pass.

Exercise real failures with MV-08, MV-09 and MV-15. MV-16 checks process cleanup. Projects supply their own commands and rules.

Run `dotnet test Preflight.slnx` from the repository root. See [the verification ledger](../../verification/Acceptance.md) for installed-tool evidence.
