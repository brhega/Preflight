# Verify Marked

This pipeline targets markedjs/marked at 495298821bfff239173c8267ee50273913b5043c on Windows. Use Node 24, npm, Git, PowerShell 7.4 or newer and a signed-in local Codex CLI. It installs locked dependencies, builds the browser and ESM bundles, and runs Marked's complete npm test script, including type, lint, spec, unit and module-format checks.

From the prepared Marked worktree, run `preflight run --config ..\Preflight\verification\marked\pipeline.json --base HEAD~1`. The comparison covers the tokenizer change and its paired fixtures. The four read-only reviews use the project's contributor guide and AGENTS.md.
