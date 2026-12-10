---
name: verify-marked
description: Verify a Marked draft change with the Marked Preflight pipeline and report the saved evidence.
---

Resolve the requested draft source and target using authorized local refs or the caller's PR tools. Prepare a separate worktree for the source and confirm its HEAD and the local target commit.

Locate pipeline.json in the verification/marked directory of the external pipeline bundle. Use Node 24, Git, PowerShell and the installed preflight command. On this Windows machine the installed Node 24 nodevars.bat can initialize an isolated command shell.

From the worktree run `preflight run --config <absolute-pipeline-path> --base <target-ref> --non-interactive`. Read the printed result.json. Summarize the evaluated revision, findings, failures and skipped checks with their evidence paths. Leave code changes and PR publication to the developer.
