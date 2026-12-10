# External pipeline examples for Windows

Copy a JSON block to a file outside the installation folder. Save review.schema.json from `preflight docs rules` and a correctness.md rules file next to it. The examples use an installed Codex CLI and PowerShell supporting -CommandWithArgs. Use the version of Node required by the target application.

## Preflight .NET solution

In correctness.md, ask the reviewer to trace selection, process outcomes and evidence against the project's Core contracts. Require each reported issue to identify an observable incorrect result.

```json
{
  "version": 1,
  "name": "Preflight .NET",
  "steps": [
    {
      "id": "restore",
      "name": "Restore packages",
      "type": "deterministic",
      "executable": "dotnet",
      "arguments": [
        "restore",
        "Preflight.slnx"
      ]
    },
    {
      "id": "build",
      "name": "Build solution",
      "type": "deterministic",
      "executable": "dotnet",
      "arguments": [
        "build",
        "Preflight.slnx",
        "--no-restore"
      ],
      "requires": [
        "restore"
      ]
    },
    {
      "id": "tests",
      "name": "Run all tests",
      "type": "deterministic",
      "executable": "dotnet",
      "arguments": [
        "test",
        "Preflight.slnx",
        "--no-build"
      ],
      "requires": [
        "build"
      ]
    },
    {
      "id": "correctness",
      "name": "Correctness review",
      "type": "agentic",
      "executable": "pwsh",
      "arguments": [
        "-NoProfile",
        "-CommandWithArgs",
        "& codex exec --sandbox read-only --ephemeral --output-schema $args[0] -o $args[1] $args[2]; exit $LASTEXITCODE",
        "{schema}",
        "{result}",
        "Read {rules}. Inspect git diff from {mergeBase} to the working tree plus nonignored untracked files. If no base was supplied, review local edits and the HEAD commit. Report findings only."
      ],
      "rules": "correctness.md",
      "schema": "review.schema.json",
      "format": "findings",
      "resultFile": "correctness.json",
      "onFailure": "continue"
    }
  ]
}
```

## Marked Markdown parser

In correctness.md, ask the reviewer to compare changed Markdown behavior with the project specs, renderer and parser tests. Cite the affected syntax, source location and project reference for each finding.

```json
{
  "version": 1,
  "name": "Marked",
  "steps": [
    {
      "id": "setup",
      "name": "Install locked dependencies",
      "type": "deterministic",
      "executable": "cmd.exe",
      "arguments": [
        "/d",
        "/c",
        "npm",
        "ci"
      ]
    },
    {
      "id": "build",
      "name": "Build distribution",
      "type": "deterministic",
      "executable": "cmd.exe",
      "arguments": [
        "/d",
        "/c",
        "npm",
        "run",
        "build"
      ],
      "requires": [
        "setup"
      ],
      "include": [
        "src/**",
        "package*.json",
        "*.config.js"
      ]
    },
    {
      "id": "tests",
      "name": "Run full Marked suite",
      "type": "deterministic",
      "executable": "cmd.exe",
      "arguments": [
        "/d",
        "/c",
        "npm",
        "test"
      ],
      "requires": [
        "setup"
      ],
      "onFailure": "continue"
    },
    {
      "id": "correctness",
      "name": "Correctness review",
      "type": "agentic",
      "executable": "pwsh",
      "arguments": [
        "-NoProfile",
        "-CommandWithArgs",
        "& codex exec --sandbox read-only --ephemeral --output-schema $args[0] -o $args[1] $args[2]; exit $LASTEXITCODE",
        "{schema}",
        "{result}",
        "Read {rules}. Inspect git diff from {mergeBase} to the working tree plus nonignored untracked files. If no base was supplied, review local edits and the HEAD commit. Report findings only."
      ],
      "rules": "correctness.md",
      "schema": "review.schema.json",
      "format": "findings",
      "resultFile": "correctness.json",
      "onFailure": "continue"
    }
  ]
}
```
