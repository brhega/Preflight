# Configure a project with an external agent

Read `preflight docs pipeline`, `preflight docs rules` and `preflight docs examples`. Inspect the application's actual CI configuration, scripts, test suites and contributor standards. Save a project-specific definition and focused rules in the developer's chosen pipeline directory.

Run validation and plan against a prepared worktree. Run the complete pipeline, inspect its JSON and follow the report links. Record which commands and checks apply on the supported host.

Adapt this SKILL.md to name the project, definition and target-ref discovery procedure.

```markdown
---
name: verify-draft
description: Prepare a draft change in an isolated Git worktree, run its trusted Preflight definition, and summarize the saved verification evidence.
---

Resolve the requested project's source and target refs with the caller's authorized Git or PR tools. Fetch the required refs when authorized. Prepare an isolated worktree and verify HEAD and the target commit.

From that worktree, run `preflight run --config <trusted-pipeline.json> --base <local-target-ref> --non-interactive`. Use the printed JSON path or locate the exact run with `preflight results --run <id>`.

Read the saved result. Report failures, findings, skipped checks, evaluated revisions and artifact paths. Leave fixes and PR publication to the developer.
```
