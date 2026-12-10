# MV-04 · DocFX release history

This independent run checks two consecutive upstream commits included in DocFX v2.82.0. The first shares member markup across the default and modern templates. The second compiles C# 15 declarations and records DocFX's extracted API metadata and rendered page snapshots. The comparison covers 22 files, 8,675 inserted lines and 429 deleted lines. Both commits and the full diff came from the public repository. [Template change](https://github.com/dotnet/docfx/commit/436a0ba) · [C# change](https://github.com/dotnet/docfx/commit/b9f511c9695085355a7affdc74a6ffc719693dfb)

The standalone clone `../Preflight-MV-DocFX-Release` had a clean working tree and the public GitHub origin. The installed Preflight version was 1.0.5. From that clone, both planning and execution used the [same 24-step definition](docfx/docfx-windows.json), output schema and four separate review rules as the corrective DocFX runs. The plan selected every step. The frontend, backend, package and site stages operate on the source at the selected revision.

```powershell
git switch --detach b9f511c9695085355a7affdc74a6ffc719693dfb
preflight plan --config ../Preflight/verification/docfx/docfx-windows.json --base 0c0b38a67d44491a69e1a9b476f209be3ecfa498
../Preflight/verification/docfx/run-windows.cmd --base 0c0b38a67d44491a69e1a9b476f209be3ecfa498 --non-interactive
```

Run `8ff3ae33-c5be-402b-ab50-996129b78ad6` stores its artifacts under `%LOCALAPPDATA%\Preflight\Runs\2E855BA34DA909F7A0F3B839\8ff3ae33-c5be-402b-ab50-996129b78ad6`. The final record and browser inspection determine this run's outcome.

The Release solution build finished with zero warnings and errors. The template build, ESLint, Stylelint and TypeScript stages passed. All 16 Node tests at this upstream revision passed. The full .NET suite ran in 4m 24.291s with 1,419 passes, 14 existing project skips and zero failures. Its snapshot assembly reported four passes and one skip. The counters are in `logs/template-test.out.txt` and `logs/dotnet-test.out.txt` within the run.

## First run failed

All 20 deterministic commands exited 0, but the initial run did not verify clean source. DocFX's `SamplesTest` enables local snapshot acceptance unless `BUILD_SERVER=true`. The test command rewrote 73 tracked snapshot files. Its reported test counters above do not establish that the committed snapshots matched. The resulting review request was 1,115,250 characters. Each reviewer exited 1 after the client's 1,048,576-character limit prevented source inspection. The runner preserved the failures in `steps/` and `logs/` and printed `Failed`. The enclosing PowerShell command returned 1.

The original worktree was clean. The generated differences were saved in `%TEMP%\Preflight-MV04-release-8ff3ae33-autoaccepted.patch`, SHA-256 `D30F23964AE196795B0F6B5323B3411EE674C0A6B68259F83B72890E5FA4987A`. Only those 73 generated files were restored. Git reported an empty working tree afterward.

## Strict rerun

The external test step sets `BUILD_SERVER=true` for its process. The reviewer wrapper sends large comparisons as an inventory of every changed file with exact Git commands for reading the complete diff, including generated snapshots. Short comparisons still use the inline patch. The definition hash is `C3FB3DD9D39D9B36C4B39A32DFE7337A4ABF8E93B77320049F71957518C32557` and the wrapper hash is `C6DCAE7BD94514784EA5B050333DD3509FD8DD8ECE64A8C9C4F7CB680D315B49`. Run `3936d66a-ed84-4997-b555-7c908359d52f` used the same source, base, full invocation and four rules.

The first run's canonical JSON also warned that the evaluated state changed. An isolated Chrome session set offline before opening its `file:` report showed **Failed**, 24 expandable checks, one stylesheet and 79 links. The strict rerun's full .NET suite then reported 1,416 passes, 14 upstream skips and three failures in 4m 22.921s. `SamplesTest.CSharp`, `SamplesTest.Seed` and `SamplesTest.Extensions` each raised `VerifyException` while comparing against the committed expectations. Git reported zero tracked or untracked changes after the comparison. This historical release run is failure evidence.

All four real reviewers completed the strict run. The architecture, correctness, simplification and test-quality logs recorded 51, 95, 41 and 61 successful inspection commands respectively. The architecture reviewer traced the missing `changeVersion`, `changeLocale` and `changeMoniker` fields to the default template. Correctness and simplification reported zero findings. Test quality found gaps in the default collection's Implements markup, the modern member list's See Also section and the C# 15 extension-indexer test. The four findings and the deterministic failure remain in the final JSON. The offline report displayed Failed, 24 checks, one stylesheet and 79 links. The canonical result recorded no state warning.

### Independent baseline comparison

A separate clone checked out the pristine comparison commit `0c0b38a67d44491a69e1a9b476f209be3ecfa498`. Installed Preflight ran the complete deterministic workload against it with the strict definition, run `5ec6df3c-f7ce-4d2e-8d0c-22f74bbf4096`. The candidate run and this baseline produced byte-identical received files for all eight seed PDFs, nine extension pages and 46 existing C# pages. The C# table of contents changed and nine C# 15 pages are new on the candidate. For all 65 failing candidate view-model snapshots, a recursive JSON comparison found exactly the three missing selector labels and no other value differences. The eight PDF comparisons also failed on the pristine base. The test-quality reviewer separately identified that the new extension-indexer page does not assert extraction of its indexer. The original expected files remain intact. These observations document a historical verification failure.
