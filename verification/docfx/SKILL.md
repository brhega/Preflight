---
name: verify-docfx
description: Run the trusted DocFX Windows Preflight pipeline in an isolated public DocFX worktree and report the saved evidence.
---

Resolve the requested source commit and target ref. For a PR, use its actual target branch. Fetch missing refs from the authorized public DocFX remote. Prepare an isolated worktree if one was not supplied. Verify `git remote get-url origin`, `git rev-parse HEAD`, `git merge-base HEAD <target-ref>` and `git status --short`.

Resolve `docfx-windows.json` beside this skill and work from the target worktree. Keep dependency installation, template generation and the build inside Preflight. Use the supplied `run-windows.cmd` launcher when the host uses side-by-side Node installations or shares .NET build servers across access tokens. [Setup guide](README.md)

Run `preflight validate --config <definition> --base <target-ref> --non-interactive` and `preflight plan` with the same options. Check the source and merge-base commits, changed paths, recommended checks and added prerequisites.

Run `preflight run --config <definition> --base <target-ref> --non-interactive`. Omit the base for a requested all-checks run regardless of the diff. For a mode-specific request, use `preflight deterministic` or `preflight agentic`.

Read the printed `result.json` or locate it with `preflight results --run <run-id>`. Open the corresponding step logs and raw artifacts for failures or findings. Report the run ID, revisions, outcome, selected and skipped checks, test failures, actionable findings and paths to both reports. Distinguish a reviewer execution error from a completed review with zero findings.
