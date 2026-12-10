# Verify DocFX on Windows

Run the installed Preflight CLI from a DocFX worktree. Keep this directory together outside that worktree. Use `docfx-windows.json` for new runs. The original `pipeline.json` and `review.schema.json` preserve the initial failed-run evidence. The current definition uses DocFX's Windows CI commands, including package distribution and site generation. [DocFX CI](https://github.com/dotnet/docfx/blob/313077c44426d596596696a799f0d672bf347920/.github/workflows/ci.yml)

## Prepare the host

Use Git with Git LFS, Node 24 with npm, .NET SDKs and runtimes 10 and 11, PowerShell 7, the installed `preflight` command and an authenticated Codex CLI. The first run needs access to the public dependency registries, GitHub, the Playwright browser download and the review service. Follow the project's contributor prerequisites for Visual Studio. [DocFX README](https://github.com/dotnet/docfx/blob/313077c44426d596596696a799f0d672bf347920/README.md#build-and-test) · [Build action](https://github.com/dotnet/docfx/blob/313077c44426d596596696a799f0d672bf347920/.github/actions/build/action.yml)

Check the toolchain from the target worktree.

```powershell
preflight --version
git remote get-url origin
git lfs version
dotnet --list-sdks
dotnet --list-runtimes
node --version
npm --version
codex login status
```

## Run the checks

From the public DocFX worktree next to this Preflight checkout, validate the external definition and preview the comparison. Use the actual target ref for a branch review. `HEAD~1` evaluates the last commit plus local edits.

```powershell
$config = (Resolve-Path ../Preflight/verification/docfx/docfx-windows.json).Path
preflight validate --config $config --base HEAD~1 --non-interactive
preflight plan --config $config --base HEAD~1 --non-interactive
```

If `node --version` reports 24.x, run the full pipeline directly.

```powershell
preflight run --config $config --base HEAD~1 --non-interactive
```

On the onboarding host, Node 22 is active and NVM also has 24.11.0. Run this command from the DocFX worktree. The launcher selects Node 24 and disables shared .NET build processes for this run. This avoids reusing a server started under a different access token.

```powershell
..\Preflight\verification\docfx\run-windows.cmd --base HEAD~1 --non-interactive
```

Omit `--base HEAD~1` to select every check regardless of changed paths. The reviewers then inspect the latest commit and local edits. For interactive selection and automatic report opening, omit `--non-interactive` and run in a terminal. Use `preflight deterministic` or `preflight agentic` for a partial run.

## Coverage

| Check | Project behavior exercised |
| --- | --- |
| Templates | Install the npm lockfile, build default and modern assets, run ESLint and Stylelint, and run TypeScript and Node tests. |
| Solution | Restore from NuGet.org, build the Release .NET 10 solution with warnings as errors, verify formatting, install Chromium headless shell, and run every solution test module. |
| Distribution | Build the CLI across target frameworks, pack, publish, repack and execute the project's verification script. It checks templates, HTML and PDF through tool installations on .NET 10 and 11 and the published CLI. |
| Documentation | Build the seed assembly and generate the main and seed sites. |
| Reviews | Four fresh, read-only `codex exec` commands read their assigned rules and Git changes, inspect affected callers and tests, and write structured findings. Preflight fails an incomplete review. |

Template changes select the .NET build, distribution tests and docs because all three ship or consume the generated assets. A C# test change selects formatting. Changes to common CI and build inputs select the checks they affect. A failed prerequisite blocks its dependents and independent checks continue. The .NET build steps preserve binary logs in the run directory. [Template commands](https://github.com/dotnet/docfx/blob/313077c44426d596596696a799f0d672bf347920/templates/package.json) · [Formatting workflow](https://github.com/dotnet/docfx/blob/313077c44426d596596696a799f0d672bf347920/.github/workflows/lint.yml) · [Package checks](https://github.com/dotnet/docfx/blob/313077c44426d596596696a799f0d672bf347920/test/VerifyToolPackage.ps1) · [Docs build](https://github.com/dotnet/docfx/blob/313077c44426d596596696a799f0d672bf347920/.github/actions/build-docs/action.yml)

## Read a run

Use the printed `result.json` and `report.html` paths or reopen the exact run with `preflight results --run <run-id> --open`. Record the compared revisions, final outcome, skipped or blocked checks, test failures and reviewer findings. The CLI returns 0 for a pass, 1 for findings, 2 for a failed, stale or empty run or invalid input, and 130 for cancellation. [Reusable invocation skill](SKILL.md) · [Onboarding transcript](onboarding.md)

The verification records cover [first-time onboarding](MV-02.md), [dependency preparation and blocked dependents](MV-03.md), and the [complete Windows run](MV-04.md).

Use `docfx-windows-wrapper.json` with `--config` to run the last PowerShell-based definition. Earlier run records use the original filename, `docfx-windows.json`, for the definitions they recorded.
