# Troubleshooting

- For a missing comparison ref, resolve or fetch the intended target outside Preflight. Retry with its local name.
- For an invalid definition, correct the reported step, field or path and repeat validation. Include skipped steps in the correction.
- For a command launch failure, check the working directory and executable with the same account. Launch Windows shims through an explicit shell.
- For a failed build or test, open its stdout and stderr links in report.html. Fix the underlying failure and rerun.
- For an invalid review, inspect the raw output and agent stderr. Check authentication, schema and the {result} argument. Empty findings require a successful command and valid JSON.
- For stale evidence, inspect changes to tracked files, nonignored untracked files, the base, definition and rule files. Rerun after stabilizing the source.
- If the browser does not open, use the printed absolute report path or preflight results --run <id> --open.
- For storage errors, check free space and write access to the local application data folder. Only a saved result.json proves finalization.
