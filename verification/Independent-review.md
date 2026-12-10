# Independent review of Preflight V1

## Architecture and package contents

The review used Design and Requirements v0.3, Acceptance Criteria v0.3, and Implementation Guidance v0.5. The solution has five Interface and Service pairs for PipelineManager, ExecutionEngine, PipelineAccess, SourceAccess, and RunAccess. Composition registers the implementations. The CLI calls the Manager and owns Spectre.Console, report rendering, and browser launch. All 15 projects have a README. Core has no project reference to the CLI and no package reference to Spectre.Console or System.CommandLine.

The Interface projects own the request, source, plan, step, finding, and result types that cross project boundaries. Validation, selection, command classification, and aggregation use the Engine contract. Repository inspection, definition reading, and fixed-root history have separate Access implementations. Integration tests exercise the same registered Manager without a CLI, including a run without an observer.

The 1.0.4 package in the local feed contained seven guide topics and the reusable `verify-draft/SKILL.md`. All eight files matched the source and installed copies byte for byte. Each `preflight docs <topic>` command printed the corresponding installed file. All 12 Preflight assemblies in the installation matched the package. The package SHA-256 was `20E7CFFED58AE50D4855CED7D549391407BAEFDCBAA257179DA254706C60B014`.

## Regression checks

The added tests check project references, cancellation after a step completes, exit codes and HTML for six batch outcomes, and explicit open of a missing report. Core tests check artifact identifiers ending in a newline, a Git worktree override inherited from a caller, missing local schema references in unselected steps, and deterministic-mode prerequisites. Each successful integration test now removes only its own new run folders. Failed tests retain their evidence.

The first missing-reference check reproduced an incorrect success. A later step declared `{"$ref":"#/$defs/missing","$defs":{}}` and the CLI printed `Definition is valid.` with exit 0. Release tests verified that the corrected validator rejects both missing static and missing dynamic references while accepting a valid recursive dynamic anchor. The installed 1.0.4 CLI also accepted a dynamic reference to an ordinary anchor, a dynamic reference to a JSON pointer, and a static JSON pointer to a definition.

The 1.0.2 planner also selected an agentic review required by a deterministic check in deterministic-only mode. The focused test failed before the correction. It passed after the planner rejected that selection and named the dependent and reviewer. An unrestricted mixed plan still selects both.

Source fingerprints are sampled at step boundaries. A command that edits and restores a file entirely within one step can leave the same fingerprint. The automated Windows timeout test verified cleanup of a real launcher and descendant. Installed run `30479f86-7bcc-4e74-affe-3f86d95742e7` tested three immediate native `cmd.exe` launchers. All child PIDs were gone before age 4.3 seconds of a 30-second sleep. `CommandExecution.cs` starts the process before `ProcessJob.Attach` assigns the Windows job. The checks establish cleanup for the measured cases.

## Shipped pipeline examples

Both definitions came directly from the JSON blocks printed by installed 1.0.4 `preflight docs examples`. Both used the output schema printed by `preflight docs rules` and the project's correctness instructions from the example. The schema SHA-256 was `F5E826CE9A7DB968836FD86241C9888707F3D570A34FAC8445F982D5B0764C57`.

| Example | Checkout | File SHA-256 of the extracted pipeline |
| --- | --- | --- |
| Preflight .NET | Disposable Git snapshot of the implementation and regression tests, HEAD `8ce5d5c667a6cf9e54509698e761c7ffbc273102` against `73a1c49551cec7d3b52f79795e9d1eeedf1cccfe` | `04E12A56F32CAF6F70F4BEE22DE00844ABC8E01218F2FD56A35D067500241B4C` |
| Marked | Public `markedjs/marked` HEAD `495298821bfff239173c8267ee50273913b5043c` against `c85d5823ef12185a10ff97ec340c94f915565782` | `9994042A418D33C9261F925A4D89596A18D8B41F100D3D56F759890BB54211EE` |

The installed command ran from each checkout as `preflight run --config <external-pipeline.json> --base <comparison-commit> --non-interactive`. The inputs and worktrees are under `%TEMP%\Preflight-shipped-examples-fudzujm4.2sa`.

The Marked example finished in 9 minutes 40 seconds. Setup, build, tests, and the independent reviewer each exited 0. The upstream spec suite passed 2,159 tests. Unit tests reported 365 passes, one skip, and zero failures. The reviewer reported two medium findings. A lazy equals line became a heading in a nested list paragraph at `src/Tokenizer.ts:633`, and after an ordered marker at `src/Tokenizer.ts:669`. Preflight returned `Findings` and exit 1. The worktree stayed clean and the final record reported no state warning.

The Marked evidence is under `%LOCALAPPDATA%\Preflight\Runs\899212912C8398AC09856E9C\fff4ab34-47ca-49b9-93cb-396397a100c4`. The report links to the raw review and step logs.

The .NET example finished in 15 minutes 56 seconds. Restore, build, the test suite, and the independent reviewer each exited 0. All 25 tests passed, including eight CLI cases, seven Core unit tests, and ten Core integration tests. The separate architecture test also passed from a temporary `--artifacts-path` outside the repository. The reviewer reported three findings. Preflight returned `Findings` and exit 1. The worktree stayed clean and the record reported no state warning.

| .NET reviewer finding against the 1.0.4 snapshot | Observed behavior |
| --- | --- |
| Deterministic selection, medium | The initial recommendation included an audit requiring an excluded review. The invalid recommendation prevented the user from selecting an independent build. |
| Windows schema URI, medium | The installed `validate` command exited 2 for a schema with `file:///C:/schemas/check.json` as its ID and `file:///c:/schemas/check.json#node` as a dynamic reference to its own anchor. |
| Test cleanup, low | The test compared Git's worktree spelling to Windows' temp-directory spelling case-sensitively. The test now uses the host's path case rules. |

The .NET evidence is under `%LOCALAPPDATA%\Preflight\Runs\C81FE847AC769F421A26ACEF\ab8d1bd6-32a0-48a8-9fb7-3ede0a2e4e48`. The canonical result contains each finding and its rationale.

## Follow-up on the .NET reviewer findings

The same public serve-static checkout reproduced the selection failure on 1.0.4. In a real terminal, `preflight deterministic` exited 2 after naming the audit and required reviewer. The selection prompt never appeared. The external definition is `%TEMP%\Preflight-MV19-isolated-rgm1s0cf.upn\selection-recovery.pipeline.json`.

The follow-up source tests used an external artifacts directory and uppercase `TEMP` and `TMP`. Git returned the original mixed-case spelling for the same test directory. All 27 tests in the first build passed, including both Windows URI cases, the cleanup regression, and the architecture test. A separately rebuilt 28th test passed through the public Manager. The Manager rejected the invalid initial selection, accepted the corrected selection, revalidated the source and definition, and executed only the selected Git check.

The global 1.0.5 tool accepted the different drive-letter spellings of the same schema URI (exit 0) and rejected `#Node` when only `#node` existed (exit 2). The invalid unattended deterministic selection still exited 2 and named both affected steps.

On the same interactive serve-static command, deselecting the audit produced “Run 1 of 3 checks?” The confirmed run passed all 92 upstream tests in Mocha and returned exit 0. The canonical record marks `correctness` and `audit` skipped and `tests` passed. Only the test step produced process logs. The worktree remained clean and the record had no state warning. Run `5ba3290e-581f-4f00-81b5-f7d3771602c7` is under repository key `70C6338702AF1DF146DE8106`.

The 1.0.5 package SHA-256 was `DAB136C4A444A8F59F137F50BA7A6A28C254C6431BC535AC26BFCBD464BE2840`. All eight guide assets and 12 Preflight assemblies matched the user-wide installation byte for byte. All seven topics printed the shipped guide text. The complete guide workflows ran on 1.0.4. The 1.0.5 runs covered the repaired selection and schema cases. The independent review found no remaining blocker in those cases.

## Browser-launch failure on Windows

**MV-19 and AC-18.12 passed on installed versions 1.0.0 and 1.0.4.** Real interactive runs completed the upstream `expressjs/serve-static` suite at commit `6e3606f2892df213e8fa738b51a36ba711e86ce8`. Mocha reported 92 passing tests each time. Windows then refused to open the saved HTML. The CLI preserved the passing result and exited 0.

The test host ran the entry point from the unmodified, user-installed `Preflight.Cli.dll` in a Windows terminal. The operator accepted the selection and confirmed execution. When the CLI printed its history command, the host gave only its own process an empty view of the Windows association registry using `RegOverridePredefKey` and a disposable volatile key. The upstream tests and artifact writes had already finished. The CLI made its normal shell-open call. A direct call in the same isolated context returned Windows error 1155, “No application is associated with the specified file for this operation.” Afterward, the user's HTML association was still `ChromeHTML` and zero `PreflightVerification-*` test keys remained.

| Observation | Result |
| --- | --- |
| Verification | One selected step passed, zero findings, CLI exit 0 |
| 1.0.0 run | `09390899-12c4-444c-bd72-aef5ba1a8584`, repository key `70C6338702AF1DF146DE8106` |
| 1.0.4 run | `7457cd9d-6b5a-4215-b38d-69d8f862c781`, same repository key |
| Terminal | Printed the absolute JSON and report paths, the Windows launch error, and the exact `preflight results --run <id> --open` retry command |
| Saved 1.0.4 evidence | `result.json` contained 2,144 bytes, `report.html` contained 2,756 bytes, and `logs/tests.out.txt` retained `92 passing (500ms)` |
| Explicit reopen | Version 1.0.4 returned exit 2 under the same shell failure. Both files retained their SHA-256 hashes. |

The files remain under `%LOCALAPPDATA%\Preflight\Runs\70C6338702AF1DF146DE8106\<run-id>`. [MV-19](MV-19.md) records normal browser launch, and [MV-20](MV-20.md) records opening a saved report from another repository.

The disposable host source and executable are under `%TEMP%\Preflight-MV19-isolated-rgm1s0cf.upn`. The verification used the following invocation from the serve-static checkout.

```powershell
$fixture = Join-Path $env:TEMP 'Preflight-MV19-isolated-rgm1s0cf.upn'
$probe = Join-Path $fixture 'bin/Debug/net10.0-windows/Probe.dll'
$package = Join-Path $env:USERPROFILE '.dotnet/tools/.store/preflight.cli/1.0.4/preflight.cli/1.0.4/tools/net10.0/any/Preflight.Cli.dll'
dotnet $probe $package run --config (Join-Path $fixture 'pipeline.json')
```
