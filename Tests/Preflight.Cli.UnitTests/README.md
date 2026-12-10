# Preflight.Cli.UnitTests

Presentation tests exercise CLI commands, HTML encoding and exit status mapping.

Project references include `Preflight.Cli`.

ReportTests verify HTML encoding and relative evidence links. RunCommandTests verify report creation and exit codes for batch outcomes, and a failed explicit open when the report is missing. MV-17 and MV-19 exercise the installed terminal and default browser.

Run `dotnet test Preflight.slnx` from the repository root. See [the verification ledger](../../verification/Acceptance.md) for installed-tool evidence.
