# Preflight

Run local builds, tests and independent reporting-only reviews before peer review. Start in an existing Git worktree with a trusted external JSON pipeline.

```powershell
preflight plan --config C:\Pipelines\project.json --base origin/main
preflight run --config C:\Pipelines\project.json --base origin/main
```

Select checks with Space. Press Enter to see the final selection, including required preparation. Confirm to start. Ctrl+C cancels a run. An interactive run opens its HTML report when evidence is ready.

Use `preflight deterministic` or `preflight agentic` with the same options to filter the run. Use `--non-interactive` for scripts. Redirecting input or output also suppresses prompts and browser launch. Use `preflight validate --config <path>` to check the full definition.

| Command | Contents |
| --- | --- |
| preflight docs pipeline | JSON fields, defaults, paths and selection |
| preflight docs examples | Complete .NET and npm definitions |
| preflight docs rules | Independent reviews, rules and schemas |
| preflight docs skills | External agent onboarding and invocation skill |
| preflight docs results | Outcomes, JSON, report and history |
| preflight docs troubleshooting | Resolve setup and execution failures |

Use the .NET 10 SDK to install a package from your private directory. Substitute the version supplied by the package author.

```powershell
$feed = Join-Path $env:LOCALAPPDATA Preflight/Packages
dotnet tool install --global Preflight.Cli --source $feed --version 1.0.0
preflight --version
dotnet tool update --global Preflight.Cli --source $feed --version 1.0.5
```

Your external agent prepares branches and worktrees. Review the reported evidence, make corrections separately and rerun. PR approval and publication belong to the developer.
