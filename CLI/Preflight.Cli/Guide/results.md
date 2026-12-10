# Run results

On Windows, results live under %LOCALAPPDATA%\Preflight\Runs\<repository-key>\<run-id>. Linked worktrees share a key derived from the common Git directory. A new run gets a new ID. Removing the worktree or updating the tool preserves the evidence.

Interactive runs open report.html in the default browser. Batch runs save it alongside result.json. The offline report groups findings by check and severity and links to the recorded evidence. Use the JSON for automation.

| Command | Result |
| --- | --- |
| preflight results | Latest run for this repository |
| preflight results --list | Repository history, or all runs outside Git |
| preflight results --run <id> | Exact run from any directory |
| preflight results --open | Open the latest report |
| preflight results --run <id> --open | Open an earlier report |

Exit 0 indicates a passed selected run. Exit 1 indicates completed verification with findings. Exit 2 covers failed, stale or empty verification and input errors. Exit 130 indicates cancellation. Inspect the JSON to distinguish outcomes.

A step with a valid review can have `"execution": "completed"` and `"outcome": "findings"`. A missing required output has `"execution": "error"` and `"outcome": "failed"`. The run includes every step, its selection and reason, timing, exit code and paths to its logs and evidence.

Example fields from a step record:

```json
{"id":"test","selected":true,"execution":"completed","outcome":"failed","exitCode":1,"findings":[]}
```

Example fields from a consolidated record:

```json
{"version":1,"pipeline":"Marked","outcome":"findings","findingCount":1,"steps":[{"id":"correctness","execution":"completed","outcome":"findings","findings":[{"description":"The changed branch discards the token.","file":"src/Lexer.ts","line":42}]}]}
```

Each complete record also includes its run identity, timestamps, evaluated source and definition fingerprint. Edited source or rules can make previous evidence stale.
