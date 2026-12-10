---
name: verify-draft
description: Prepare a draft change in an isolated Git worktree, run its trusted Preflight definition, and summarize the saved verification evidence.
---

Resolve the requested project's source and target refs with the caller's authorized Git or PR tools. Fetch the required refs when authorized. Prepare an isolated worktree and verify HEAD and the target commit.

From that worktree, run `preflight run --config <trusted-pipeline.json> --base <local-target-ref> --non-interactive`. Use the printed JSON path or locate the exact run with `preflight results --run <id>`.

Read the saved result. Report failures, findings, skipped checks, evaluated revisions and artifact paths. Leave fixes and PR publication to the developer.
