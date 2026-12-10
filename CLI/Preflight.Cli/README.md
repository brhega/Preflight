# Preflight.Cli

The preflight command collects selections, shows progress and renders a local HTML report from the manager result.

Project references include `Preflight.Core.Composition`, `Preflight.Core.Manager.Pipeline.Interface`.

System.CommandLine maps arguments to PipelineRequest. Spectre.Console shows the selection and live progress. The CLI writes report.html from RunResult, prints the absolute paths, and opens the report after an interactive run. Failed browser launch reports the saved file location. Installed docs are read from the package's Guide directory.

See the installed docs with `preflight docs`. ReportTests check HTML encoding. MV-06, MV-17 and MV-19 cover the terminal and default browser.

Run `dotnet test Preflight.slnx` from the repository root. See [the verification ledger](../../verification/Acceptance.md) for installed-tool evidence.
