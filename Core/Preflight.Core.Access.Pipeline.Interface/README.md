# Preflight.Core.Access.Pipeline.Interface

IPipelineAccess reads an explicit JSON definition and its rule and schema inputs. PipelineDefinition and PipelineStep describe the declared commands.

This contract uses the .NET base class library.

Read a definition with `await access.ReadAsync(path, token)`. PipelineInput records its absolute path, fingerprint and ordered PipelineDefinition. PipelineStep owns command arguments, applicability globs, prerequisite IDs, timeout, failure policy, inputs and the expected output format. Callers handle read and parse failures before running any command.

AC-02 covers the definition contract. Execution policy belongs to the Engine.

Run `dotnet test Preflight.slnx` from the repository root. See [the verification ledger](../../verification/Acceptance.md) for installed-tool evidence.
