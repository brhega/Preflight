# Preflight

Run a trusted quality pipeline in a local Git worktree. The installed command runs one check at a time, captures each command's evidence and produces an offline HTML report.

## Build and install on Windows

Use the .NET 10 SDK selected by global.json. From the repository root:

```powershell
dotnet build Preflight.slnx
dotnet test Preflight.slnx
$feed = Join-Path $env:LOCALAPPDATA Preflight/Packages
dotnet pack CLI/Preflight.Cli -c Release -o $feed
dotnet tool install --global Preflight.Cli --source $feed --version 1.0.5
preflight docs
```

For an upgrade, pack a new version and use `dotnet tool update --global Preflight.Cli --source $feed --version <new-version>`.

## Verify a change

From the target worktree, pass the path to its external definition and its local target ref.

```powershell
preflight plan --config C:\Pipelines\project.json --base origin/main
preflight run --config C:\Pipelines\project.json --base origin/main
```

Use `--non-interactive` to save the JSON and report without opening a browser. The printed run ID resolves through `preflight results --run <id>` after the worktree is gone.

[Pipeline fields](CLI/Preflight.Cli/Guide/pipeline.md) · [Real project pipelines](verification/) · [Verification ledger](verification/Acceptance.md)
