# DocFX run evidence

The first four runs used installed CLI version 1.0.0, the fifth used 1.0.4 and subsequent runs used 1.0.5. Each reported build suffix `+8378608fa3c2d7c98e89f1adc880e449874b1cdf`. All used Node 24.11.0, npm 11.6.1 and SDK 11.0.100 on Windows. The SDK built net10.0 solution tests and the net10.0/net11.0 tool. Each run started with clean source at the listed detached commit. The first six used fresh linked checkouts. Subsequent runs reused the sixth checkout and reran preparation. Machine-level package and browser caches were available.

| Run ID | Worktree | HEAD | Definition | Outcome |
| --- | --- | --- | --- | --- |
| `acb2971a-8fc8-4858-b811-44b9d4fa4ffe` | `../Preflight-MV-DocFX` | `313077c` | Original `pipeline.json` | Failed in 33m 30.08s. Solution restore failed, 12 dependent checks were blocked. The seed command printed an access-denied error and reached its 1,800-second timeout. |
| `4db05600-c100-4c94-8b5b-005b6ba63bc3` | `../DocFX-MV2` | `313077c` | Original `pipeline.json` | Failed in 16m 55.41s. Both linked-worktree Git tests failed. The four reviewer logs showed denied access despite empty findings. |
| `dd5606ff-5b61-42d9-9ecc-e8e76bd81d27` | `../DocFX-MV3` | `f9ae868` | Original `pipeline.json` | Finalized in 16m 08.24s. All 20 deterministic checks passed, including 1,458 passing .NET tests and 13 project-defined skips. The tool reported a pass, but all four reviewer logs contained denied reads. This run establishes deterministic coverage only. |
| `b2dcef41-e9c0-4d62-a4ce-d308c1c54d52` | `../DocFX-MV4` | `f9ae868` | `docfx-windows.json` | Finalized with two test-quality findings in 22m 34.36s. All 20 deterministic checks passed. All four reviewers confirmed completion and recorded successful source reads. |
| `d6e85df5-feb8-4c83-86b8-293f0b6b65ee` | `../DocFX-MV5` | `a33a489` | `docfx-windows.json` | Finalized with one correctness and four test-quality findings in 32m 38.31s. All 20 deterministic checks passed. All four reviewers inspected the source and confirmed completion. |
| `0d6e05db-1cf8-42cb-b99f-a1cdf241171b` | `../DocFX-MV6` | `cc58fdd` | `docfx-windows.json` | Finalized with two simplification and three test-quality findings in 22m 39.79s. All 20 deterministic checks passed, including 1,463 .NET tests with 13 skips and 35 template tests. All four reviewers completed. |
| `11698c60-f704-45b0-91dd-bee3ac5eb7d6` | `../DocFX-MV6` | `1e579e7` | `docfx-windows.json` | Finalized with one correctness and two test-quality findings in 23m 43.73s. All 20 deterministic checks passed. The canonical reports and four completed source reviews were inspected. |
| `1a804dd3-990f-4203-9341-4c3c2a9fa37c` | `../DocFX-MV6` | `80c1bdf` | `docfx-windows.json` | Finalized with seven findings in 24m 08.06s. All 20 deterministic checks passed, including 1,468 .NET tests with 13 project skips. The four source reviews and the styled report were inspected. |
| `d771af8f-2211-4d19-907a-e771d274b373` | `../DocFX-MV6` | `a521c5c` | `docfx-windows.json` | Finalized with seven findings in 23m 18.16s. All 20 deterministic checks passed with 1,472 passing .NET tests, 13 project skips and all 35 template tests. All four source reviews and the rendered report were inspected. |
| `6d51cb39-6821-4eef-9b89-a03be0b4b526` | `../DocFX-MV6` | `e1b6b1d` | Strict `docfx-windows.json` | Finalized in 26m 57.56s with five findings. All 20 deterministic checks passed, including 1,484 .NET tests, 13 project skips, 35 template tests and 21 package-site builds. The four reviewers completed. Terminal Git status reported zero changed paths. |
| `e3a3722d-ebea-460f-8316-9ba1b944cc10` | `../DocFX-MV6` | `cc1d30e` | Strict `docfx-windows.json` | Finalized in 27m 39.44s with three test-quality findings. All 20 deterministic checks passed, including 1,486 .NET tests, 13 skips, 35 template tests and 21 package-site builds. All four reviewers completed. Terminal Git status reported zero changed paths. |
| `25a0eaab-740f-4dd3-8263-d05104ffec24` | `../DocFX-MV6` | `bb3897b` | Strict `docfx-windows.json` | Finalized in 28m 40.63s with two correctness findings and one test-quality finding. All 20 deterministic checks passed, including 1,487 .NET tests, 13 skips, 35 template tests and 21 package-site builds. All four reviewers completed. Terminal Git status reported zero changed paths. |
| `7ed3f7f1-8331-4137-b01f-adc31e068bf8` | `../DocFX-MV6` | `70fad09` | Strict `docfx-windows.json` | Finalized in 32m 55.69s with six findings. All 20 deterministic checks passed, including 1,487 .NET tests, 13 skips, 35 template tests and 30 package-site builds. All four source reviews completed. Terminal Git status reported zero changed paths. |
| `b8abec18-cfb9-4fcd-9a99-df7e0b597b50` | `../DocFX-MV6` | `dde13fe` | Strict `docfx-windows.json` | Finalized in 30m 36.48s with six findings. All 20 deterministic checks passed, including 1,496 .NET tests, 13 project skips, 35 template tests and 42 package-site builds. All four source reviews completed. Terminal Git status reported zero changed paths. |
| `5a1302d5-c934-4faa-a0c7-f0cd65daa060` | `../DocFX-MV6` | `9501500` | Strict `docfx-windows.json` | Finalized in 31m 49.27s with eight findings. All 20 deterministic checks passed, including 1,498 .NET tests, 13 project skips, 35 template tests, 51 package sites and three PDFs. All four reviews completed. Terminal Git status was clean. |
| `97d758b5-a423-4aea-a4a2-46968bc37b11` | `../DocFX-MV6` | `b7a8f7c` | Strict `docfx-windows.json` | Finalized in 34m 45.77s with seven findings and exit 1. All 20 deterministic checks passed. All four independent reviews completed. Both source checks were clean. |

The public target was `313077c44426d596596696a799f0d672bf347920`; the corrected local commit was `f9ae868c7341509ac85398dc38d3b9977c1e8ded`. All comparisons used merge base `9ea026a1653e34c92d63a6796812273cb127c2c3`. The initial runs supplied `--base HEAD~1`. The corrected runs used `--base 9ea026a` to include both the public template change and the local linked-worktree correction.

## Artifact paths

Each run directory is `%LOCALAPPDATA%\Preflight\Runs\2D548644DF1A90F9E6C2AFAC\<run-id>\`. The canonical files are `result.json` and `report.html` directly under that directory. Use `preflight results --run <run-id>` to resolve the two absolute paths on this host.

Step records are `steps\<id>.json`. Captured streams are `logs\<id>.out.txt` and `logs\<id>.err.txt` for executed steps. Each step record contains the exact paths or nulls for unavailable artifacts. The [definition](docfx-windows.json) supplies the 24 IDs. The two binary build logs are `evidence\solution.binlog` and `evidence\tool.binlog`. Each reviewer writes `evidence\architecture.json`, `evidence\correctness.json`, `evidence\simplification.json` or `evidence\test-quality.json`.

| Evidence | Run | Paths relative to that run directory |
| --- | --- | --- |
| Failed restore and blocked dependents | `acb2971a-8fc8-4858-b811-44b9d4fa4ffe` | `steps\restore.json`, `logs\restore.out.txt`, `logs\restore.err.txt`, `steps\build.json`, `steps\chromium.json`, `steps\dotnet-test.json` |
| Seed build access error and timeout | `acb2971a-8fc8-4858-b811-44b9d4fa4ffe` | `logs\seed-assembly.out.txt`, `steps\seed-assembly.json` |
| Upstream .NET failures | `4db05600-c100-4c94-8b5b-005b6ba63bc3` | `steps\dotnet-test.json`, `logs\dotnet-test.out.txt` |
| Incomplete original reviews | `4db05600-c100-4c94-8b5b-005b6ba63bc3` | `logs\architecture.err.txt`, `logs\correctness.err.txt`, `logs\simplification.err.txt`, `logs\test-quality.err.txt` |

The original definition SHA-256 was `A55168775BAEC4F63D498B7627A73E6E167AF1FB0ADA7E023F35F172C5EE320D`. Preflight recorded its aggregate definition fingerprint as `48C887012683084C2B8FAF8400E0B49522C5B35F24D38D7D9ABAF23E9981C5B8`. The canonical `docfx-windows.json` SHA-256 is `076F3405DE3F4A8FCC38286EF0F8432C6F4C9C09DE579CCF936656479C5E6CC0`. The external reviewer script SHA-256 is `A80285354AB11D4C0C1E15E7CD5686D2D8827828661791E35E3FCBDC76FF8E64`. [Full command transcript](onboarding.md)

## Focused reviewer runs

Run `f65831fe-26e9-4d20-a280-fcfad216a2ed` used installed 1.0.5 and `preflight agentic --config ../Preflight/verification/docfx/docfx-windows.json --base 9ea026a --non-interactive` on clean detached HEAD `d4a5b348b014e2a638b1ea35a74fe317341b1875`. All four reviewers executed and the other 20 steps were unselected. The run finalized in 11m 24.83s with five findings. Architecture and correctness independently reported the same Windows text-decoding defect. Simplification returned zero. Test quality requested coverage for a foreign Git common directory, included configuration and a genuine failed Git subprocess. The four transcripts contained 32, 47, 31 and 22 successful commands. The canonical and raw files use the [run-directory layout](#artifact-paths) above.

The offline browser opened this focused report from disk and displayed Findings, Evaluated source and Checks. It contained 24 check panels, one stylesheet and 37 links.

Run `32737dd0-5933-45ec-8aed-74be9e49f198` used the same installed command on clean `1871fde9954ff1739752c3d794c7ec81a92c8819`. It finished in 10m 07.39s with two findings and exit 1. The architecture, correctness, simplification and test-quality reviewers confirmed completion after 28, 67, 27 and 22 successful commands. Correctness found a missing edit link in an ordinary checkout with an external object store. Test quality found a compact quoted shared URL that lost its edit link when Git was unavailable. Both failures were reproduced through the previously published DocFX assembly.

Run `908b1d3c-1213-41c6-86dd-0dc5df49d1ec` used the same installed command on clean `57362cf993837fae22f619d6b94cfe9cf32afc9d`. It finished in 11m 36.71s with six findings and exit 1. The reviewers confirmed completion after 36, 18, 22 and 20 successful commands. They identified two previously supported Git section forms, one redundant check, and three missing controls covering ETag-less search, Git execution in ordinary checkouts and precedence for a commented origin section. The offline report displayed 24 check panels, one stylesheet and 37 links.

Run `81f1c6d9-5823-4777-8509-6272afb28cbf` started on clean `6b57fd63267e25690fb3d5bd1026e6daf655027c` with the earlier definition fingerprint. The external configuration changed during execution. The canonical result correctly reports stale with exit 2 after 11m 34.15s. All four reviews completed, with 31, 24, 36 and 25 successful commands respectively. Architecture and correctness independently identified a mixed-quoted Git URL that lost its published edit link. Simplification reported unused remote names. Test quality requested checks for native Git success with a shared include and for a distinct HEAD in a separate Git directory. These five findings are retained as diagnostics.

The strict configuration SHA-256 is `C3FB3DD9D39D9B36C4B39A32DFE7337A4ABF8E93B77320049F71957518C32557`. It sets `BUILD_SERVER=true` for solution tests. The current reviewer SHA-256 is `C6DCAE7BD94514784EA5B050333DD3509FD8DD8ECE64A8C9C4F7CB680D315B49`. Large comparisons use a file inventory and chunked source reads. The earlier configuration and script hashes in this record apply to the preceding complete runs.

Run `d256d794-e878-4906-a53a-f07b2a05ee65` used the strict definition on clean `9ca4e2ec2a796dfa5e46976d8950115fb92de6bb` against the original base. It finished in 11m 30.02s with three findings, exit 1 and no state warning. The aggregate definition fingerprint was `780F47935A8CDAA3AAA7E77F2D6962BD74A717D687F658832295F50ADF35C081`. Architecture and simplification returned zero. Correctness showed that a continued push URL could redirect a fetch link. Test quality requested full detached-HEAD and blank-origin controls. The four reviews confirmed completion after 77, 32, 36 and 29 successful commands.

## Reproduce the local target

Check out public DocFX commit `313077c44426d596596696a799f0d672bf347920` and apply these patches in order. Each row identifies the resulting local commit.

| Patch | Local commit |
| --- | --- |
| [Resolve linked-worktree metadata](linked-worktree.patch) | `f9ae868c7341509ac85398dc38d3b9977c1e8ded` |
| [Prove cache reuse and branch discovery](review-fixes.patch) | `a33a48908b4ef296a1689393a2a4f05939688256` |
| [Preserve nested Git references and verify cache formats](ref-and-cache-fixes.patch) | `cc58fdd52c81b2c0aa981d9d443e7f8553a45059` |
| [Exercise cached Arabic and legacy formats](cache-transition-tests.patch) | `1e579e729e9796dccc3b6bff0dbcde5535e94eb2` |
| [Exercise worktree configuration and rollback](worktree-config-and-rollback.patch) | `80c1bdf01f73dd96a8039f323c4581e370d23255` |
| [Use scoped Git configuration and verify saved cache metadata](scoped-remotes-and-persistence.patch) | `a521c5c3ce2c9fce88cdd676fa695db6c837db75` |
| [Isolate repository-local Git settings and test persisted terms](git-environment-and-reload.patch) | `d4a5b348b014e2a638b1ea35a74fe317341b1875` |
| [Decode UTF-8 Git output and verify Git fallback cases](utf8-and-git-cases.patch) | `1871fde9954ff1739752c3d794c7ec81a92c8819` |
| [Preserve ordinary checkouts and support compact shared URLs](ordinary-and-quoted-remotes.patch) | `57362cf993837fae22f619d6b94cfe9cf32afc9d` |
| [Preserve Git section settings and distinguish ETag-less sites](git-sections-and-no-etag.patch) | `6b57fd63267e25690fb3d5bd1026e6daf655027c` |
| [Decode mixed Git URLs and verify separate repository metadata](mixed-urls-and-separate-git-dir.patch) | `9ca4e2ec2a796dfa5e46976d8950115fb92de6bb` |
| [Join continued Git settings and verify detached source links](continued-urls-and-detached-head.patch) | `e1b6b1dbeb7dd433bf46e294273c0ba13f557935` |
| [Verify cached default search and share browser assertions](default-cache-and-browser-assertions.patch) | `e903389a02c14b35301807be4fae02115c99c97c` |
| [Decode escaped origin names and verify object-directory isolation](escaped-origin-and-object-directory.patch) | `cc1d30e818a40e5f2262259649611af38d7433a5` |
| [Verify spaced Git paths, mixed-case sections and quoted local URLs](git-path-and-url-fixtures.patch) | `bb3897ba69c164ef31d01cefeb7d8798ce2e2731` |
| [Resolve no-Git worktree settings and render source links from the URL path](worktree-fallback-and-rendered-links.patch) | `70fad09a05f15db800bd21a1305ed94a7c88f927` |
| [Normalize clone paths and preserve valid links without Git](clone-path-and-config-fallback.patch) | `dde13fedab54bd8dd71cbbebc249aaae5bf1e78a` |
| [Preserve provider names, encode source paths and verify isolated Git scopes](provider-and-branch-source-links.patch) | `95015008d2aee52559e07c73647f6edeb7982e34` |
| [Verify managed source links and share URI segment escaping](managed-source-links-and-uri-encoding.patch) | `b7a8f7ca3fa706291aa3271af805b928b6f520ab` |

A separate temporary bare repository loaded the upstream tree using `git read-tree`, applied each saved patch with `git apply --cached` and ran `git write-tree`. The first six patches reconstructed tree `77ba1be710d8067c9cb3bd60d86a7e2fbea2072a` at `a521c5c`. All seven reconstructed tree `427f912909e4e681a3d7e7db755b284061596d60` at `d4a5b34`. Both temporary repositories were removed.

All eight patches reconstructed tree `245f00dbf50fbd6295b2ed5deae46dee2c081269` at `1871fde` in a separate temporary bare repository.

All nine patches reconstructed tree `704e12e0a4d3f7487627c4a5f79355eb3ec8a5b7` at `57362cf`.

All ten patches reconstructed tree `dc270711e95bfcd3f62a4b679fe4c41db510951f` at `6b57fd6`.

All eleven patches reconstructed tree `dc2221c8bd5b45913b3d9ae0f3b7095b696e7bc5` at `9ca4e2e`.

All twelve patches reconstructed tree `2f3617922ffc0572711cd8ce480b15e9d0437248` at `e1b6b1d`.

The thirteenth patch reconstructed tree `ae0a1f0136589923790f70a8e20302212dd764bf` at `e903389`.

All fourteen patches reconstructed tree `d77c0339c3431fc6f265a689392cac24e78ef1ff` at `cc1d30e`.

All fifteen patches reconstructed tree `21c149dab820b6fa06e62f91d0a1b7160df39dd3` at `bb3897b`.

All sixteen patches reconstructed tree `66c832bb01cbeeba469ba0e08a90e76ef64fc174` at `70fad09`.

All seventeen patches reconstructed tree `47eb838d113762c87f8f2eacd9e3cbfd651dee62` at `dde13fe`.

All eighteen patches reconstructed tree `f77a560e1a727613f756aff597352c89d6fa1223` at `9501500`.

All nineteen patches reconstructed tree `f7f88ad484c29d1cf169ac00e64000c3dfbb0a2c` at `b7a8f7c`. The final patch SHA-256 is `6E8A8BA27B1F3B569CA9FEA466230E2C5D6542BD822D67FE979086A046EF7ED3`.
