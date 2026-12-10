# Pipeline JSON version 1

Pass an explicit trusted definition with `--config`. Each executable runs with the current account and inherits its environment. Keep credentials in the tool's existing credential store. Choose commands whose output is suitable for persistent local logs.

At the root, supply integer `version: 1`, string `name` and an ordered `steps` array. Optional `base` names a local Git ref. JSON field names are case sensitive. Unknown fields block execution.

| Step field | Value and default |
| --- | --- |
| id, name, type, executable | Required. Unique filename-safe ID, display name, deterministic or agentic, and executable name or path. |
| description | Optional explanation. |
| arguments | Array of separate strings. Defaults to empty. A Windows npm shim requires an explicit launcher such as cmd.exe with /d /c npm. |
| workingDirectory | Worktree-relative or absolute directory. Defaults to the worktree root. |
| include, exclude | Arrays of case-sensitive repository-relative globs using /, * and **. Empty include matches everything. |
| requires | IDs of earlier steps. Selection adds required steps and shows the reason. A failed prerequisite blocks every dependent. If a deterministic check requires an agentic review, deselect that check or use full mode to run both. |
| onFailure | stop (default) or continue. Findings allow later steps to run. |
| timeoutSeconds | 1 through 604800. Defaults to 1800. |
| createdByPrerequisite | Defaults to false. Set true with requires when setup creates the executable or directory. Availability is then checked at runtime. |
| rules, schema | Paths relative to the definition or absolute paths. Each agentic review requires focused rules. An optional JSON Schema (2020-12) constrains JSON output. Use a self-contained schema with local references. |
| resultFile, format | Set both to require a new raw artifact. Use a unique filename without directories. Choose file, json or findings. Agentic steps require findings. |

Arguments support `{worktree}`, `{base}`, `{mergeBase}`, `{head}`, `{rules}`, `{schema}`, `{run}` and `{result}`. Missing optional values expand to an empty string. Send native output to `{result}`. A later step can read logs or evidence by absolute path under `{run}`.

An agentic wrapper can include a top-level string named `prompt` beside `findings` in its result. Put the exact prompt sent to the reviewer in that field and allow it in the configured schema. Preflight displays it alongside the recorded command and rules in the local HTML report.

An explicit `--base` overrides the definition. The planner compares the merge base to the working tree and includes local staged and nonignored untracked paths. Both sides of a rename can select checks. Without a base, all checks in the chosen mode are recommended. Invalid refs block planning. Select an empty set for a NoChecks result.

Check the entire definition with `preflight validate --config pipeline.json`. Run `preflight plan --config pipeline.json` to see the evaluated worktree, revisions and recommendations. Neither command starts pipeline steps.
