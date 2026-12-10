# First-time DocFX onboarding transcript

The public target was `https://github.com/dotnet/docfx.git`, in the sibling worktree `../Preflight-MV-DocFX`. All Preflight authoring information came from the installed command. The source inspection and Windows tool checks ran on December 9, 2026, before the coordinated full run.

| Commands or source inspected | Observation |
| --- | --- |
| `Get-Command preflight`, `preflight --version`, `preflight --help`, `preflight run --help`, `preflight plan --help`, `preflight validate --help` | Global .NET tool, version `1.0.0+8378608fa3c2d7c98e89f1adc880e449874b1cdf`. Run, plan and validate each accept an explicit external config and a local Git base. |
| `preflight docs` plus `pipeline`, `examples`, `rules`, `skills`, `results` and `troubleshooting` | The installed guides describe Windows argument handling, prerequisites, generated directories, read-only reviews, findings schemas and exact-run lookup. |
| `git remote -v`, `git log -1`, `git rev-parse HEAD~1`, `git diff --name-only HEAD~1` | Detached HEAD `313077c44426d596596696a799f0d672bf347920` over `9ea026a1653e34c92d63a6796812273cb127c2c3`. The change touches `templates/modern/src/search-worker.ts` and `test/docfx.Tests/RtlLanguageTest.cs`. |
| `git status --porcelain=v1 --ignored -b`, `git lfs version`, `git lfs ls-files` | The checkout had no ignored, untracked or modified paths. Git LFS 3.8.1 showed 31 materialized LFS inputs. |
| `Get-Content .github/workflows/ci.yml,.github/actions/build/action.yml,.github/actions/build-docs/action.yml,.github/workflows/lint.yml` | Windows runs Release .NET 10 tests, separate tool distribution checks and docs builds. Chromium is installed by the launcher created in the CLI output. Formatting is a separate Windows workflow. Coverage collection, compatibility smoke and Percy run on Ubuntu. |
| `Get-Content templates/package.json,global.json,Directory.Build.props,test/Directory.Build.props,test/VerifyToolPackage.ps1` | Template tests include type checking. DocFX uses Microsoft.Testing.Platform, builds net10.0 and net11.0, and verifies installed and published packages by generating real HTML and PDF. |
| `README.md`, `CONTRIBUTING.md`, `.editorconfig`, `docs/docs/template.md`, search source, browser tests and CLI project references | These project references establish the review questions, expected runtime behavior, and input and output boundaries used in the four rule files. |
| `dotnet --list-sdks`, `dotnet --list-runtimes`, `pwsh --version`, `nvm list`, `node --version`, `npm --version`, `codex login status` | SDKs 10.0.401 and 11.0.100, matching runtime majors, PowerShell 7.6.10 and an authenticated Codex CLI were available. The default Node was 22.16.0 with npm 11.15.0. Node 24.11.0 was already installed alongside it. |
| `cmd.exe /d /c 'call "%NVM_HOME%\v24.11.0\nodevars.bat" && where.exe node && node --version && npm --version'` | The Node-provided child launcher selected Node 24.11.0 and npm 11.6.1. A trial with a literal quoted compound command passed by .NET's generic argument-list quoting failed in cmd.exe. The PowerShell invocation above succeeded. |
| `dotnet test --help` | The SDK printed its solution and framework options, then attempted MSBuild project evaluation and reported a failure in the sandbox. A following Git status check still showed a pristine worktree and the generated launcher, built templates and node_modules were absent. |
| `preflight validate --config ../Preflight/verification/docfx/pipeline.json --base HEAD~1 --non-interactive` | Exit 0, `Definition is valid.` |
| `preflight plan --config ../Preflight/verification/docfx/pipeline.json --base HEAD~1 --non-interactive` | Exit 0. Both changed paths appeared. All 20 deterministic checks and four reviewers were selected. The docs site added Git LFS as a prerequisite. |
| `preflight plan --config ../Preflight/verification/docfx/pipeline.json --non-interactive` | Exit 0. The no-base plan recommended every check. |

The first full run used the following command from the prepared DocFX worktree.

```powershell
cmd.exe /d /c 'call "%NVM_HOME%\v24.11.0\nodevars.bat" && preflight run --config "..\Preflight\verification\docfx\pipeline.json" --base HEAD~1 --non-interactive'
```

## Restore diagnosis

Run `acb2971a-8fc8-4858-b811-44b9d4fa4ffe` passed the template installation, build, lint and tests. The solution restore exited 1 after 14.96 seconds with empty output. Its dependent solution build recorded `Prerequisite did not pass: restore`. The independently started seed assembly build logged an access-denied error while creating its `obj` directory.

From the public DocFX clone, `git worktree add --detach ../Preflight-MV-DocFX-Diagnose 313077c44426d596596696a799f0d672bf347920` created a separate diagnostic checkout. These commands ran from that checkout.

```powershell
dotnet restore docfx.slnx --source https://api.nuget.org/v3/index.json -m:1 -v:minimal
dotnet restore docfx.slnx --source https://api.nuget.org/v3/index.json -m:1 --disable-build-servers -v:minimal
```

The first command exposed an access denial creating `src/Docfx.Plugins/obj`. The second restored the solution. The diagnostic seed assembly then built with zero warnings and errors using these process-local settings.

```powershell
$env:DOTNET_CLI_USE_MSBUILD_SERVER='0'
$env:MSBUILDDISABLENODEREUSE='1'
$env:UseSharedCompilation='false'
dotnet build samples/seed/dotnet/assembly/BuildFromAssembly.csproj -p:RestoreSources=https://api.nuget.org/v3/index.json
```

A new linked worktree, `../DocFX-MV2`, was created at the same commit. Before the retry, `git status --porcelain=v1 --ignored -b` showed only detached HEAD. `Test-Path` returned false for `templates/node_modules`, `src/Docfx.App/templates`, `src/docfx/bin`, `src/docfx/obj` and `drop`. The installed validate and plan commands both exited 0 and selected all 24 checks. The full invocation above ran in a fresh PowerShell process with the three build-server settings. The [Windows launcher](run-windows.cmd) applies those settings for subsequent runs.

## DocFX linked-worktree correction

Run `4db05600-c100-4c94-8b5b-005b6ba63bc3` restored successfully in 22.63 seconds. The .NET solution built with zero warnings and errors. All 35 template tests passed. The full .NET suite ran 1,470 tests in 5m 18s, with 1,455 passes, 13 project-defined skips and two failures. Both `GitUtilityTest.Environment_ForBranchName` and `GitUtilityWithSourceRepositoryUrlTest.TryGetFileDetailTest` received a null file detail.

The linked checkout had a `.git` pointer file. Its private Git directory contained `HEAD` and a `commondir` file pointing to `../..`. The remote URL was in that common directory's `config`. DocFX resolved the pointer, then looked for the config in the private directory and for HEAD below the pointer file. Reproducing this took two read-only commands.

```powershell
git rev-parse --git-dir --git-common-dir
Get-Content (Join-Path (git rev-parse --git-dir) commondir)
```

The [local target patch](linked-worktree.patch) reads HEAD from the private directory and the remote from the common config. A regression test creates this layout inside an ordinary checkout and checks the remote and the document's worktree-relative path. The diagnostic command below passed all 176 DocFX.Common tests. A trial with the new test in its own fixture exposed the existing suite's process-wide branch initialization. The final test uses the project's existing Git environment fixture.

```powershell
dotnet test --project test/Docfx.Common.Tests/Docfx.Common.Tests.csproj -c Release -f net10.0 --no-restore
```

The corrected target was committed locally as `f9ae868c7341509ac85398dc38d3b9977c1e8ded`. To reproduce it with a fresh public checkout, apply `linked-worktree.patch` to public commit `313077c44426d596596696a799f0d672bf347920` and commit locally. The public comparison base remains `9ea026a1653e34c92d63a6796812273cb127c2c3`.

After both Release builds, separate PowerShell processes called the compiled API on each worktree's README. The upstream binary returned null. The corrected binary returned `https://github.com/dotnet/docfx.git`, the exact detached commit `f9ae868c7341509ac85398dc38d3b9977c1e8ded` and `README.md`. This also exercised HEAD discovery outside the test suite's branch override.

```powershell
$dir = (Resolve-Path src/docfx/bin/Release/net10.0).Path
Add-Type -Path "$dir/Docfx.Plugins.dll"
Add-Type -Path "$dir/Docfx.Common.dll"
[Docfx.Common.Git.GitUtility]::TryGetFileDetail((Resolve-Path README.md).Path)
```

Local verification used `git worktree add --detach ../DocFX-MV3 f9ae868`. The new checkout had no tracked or ignored changes, node_modules, generated templates, CLI binaries, obj or distribution output. Installed validation and planning both exited 0 and selected all 24 checks across four changed paths. This command started run `dd5606ff-5b61-42d9-9ecc-e8e76bd81d27` from that checkout. The launcher selected the original `pipeline.json` at the time of this run.

```powershell
..\Preflight\verification\docfx\run-windows.cmd --base 9ea026a --non-interactive
```

## Reviewer execution audit

The upstream run's four review commands exited 0 and returned empty findings. Each stderr log contained rejected reads. The architecture reviewer explicitly reported that it could access neither the rules nor the worktree. Those four reported passes do not establish review completion.

The definition used for onboarding launched [review.ps1](review.ps1) with the [completion schema](completed-review.schema.json). The wrapper sends the assigned rules, tracked diff and untracked path list through stdin. Codex uses its existing configuration and a fresh, ephemeral, read-only session to inspect affected source and tests. The reviewer can set `reviewCompleted` to false. The wrapper checks this field and fails the step for false, missing or mistyped values.

A live architecture smoke review read `GitUtility.TryGetFileDetail`, markdown and REST API consumers, .NET metadata callers, project references and tests. It returned `{"reviewCompleted":true,"findings":[]}`. Software discovery and file reads appeared in the execution transcript.

The new definition retained all 20 deterministic checks. A fourth checkout, `../DocFX-MV4`, was created at `f9ae868c7341509ac85398dc38d3b9977c1e8ded`. Before execution, `git status --porcelain=v1 --ignored -b` showed only detached HEAD, and the five dependency and output checks listed above all returned false. Installed validate and plan exited 0. All 24 checks were selected against `9ea026a`. The installed tool reported `1.0.0+8378608fa3c2d7c98e89f1adc880e449874b1cdf` immediately before this command started run `b2dcef41-e9c0-4d62-a4ce-d308c1c54d52`.

```powershell
$env:DOTNET_CLI_USE_MSBUILD_SERVER='0'
$env:MSBUILDDISABLENODEREUSE='1'
$env:UseSharedCompilation='false'
cmd.exe /d /c 'call "%NVM_HOME%\v24.11.0\nodevars.bat" && preflight run --config "..\Preflight\verification\docfx\docfx-windows.json" --base 9ea026a --non-interactive'
```

## Source-backed findings and corrections

The run above finalized with all 20 deterministic checks passing. Architecture, correctness and simplification returned no findings. The test-quality reviewer reported two medium findings. All four reviewers returned `reviewCompleted: true` and their logs recorded successful reads. A local browser opened the saved styled report and showed the Findings heading, 24 check panels, two medium findings and 79 evidence links.

**Cached search.** Rebuilding an index on every worker startup returned the same titles in the previous browser test. The corrected fixture serves an ETag from the HTTP server and disables HTTP response caching. The first response supplies a unique search term. The second keeps the ETag and document key, removes the term and changes the title. Only a reused index can find the first term and render the second title. The focused Chromium test passed in 21.92s. A temporary diagnostic change replaced `lunr.Index.load(value)` with `createIndex(data, lunrLanguages)` and rebuilt the templates. The same test failed at its new assertion, with expected `["Updated title"]` and actual `[]`. The mutation was restored.

```powershell
dotnet test --project test/docfx.Tests/docfx.Tests.csproj -c Release -f net10.0 --no-restore -- --filter-method Docfx.Tests.RtlLanguageTest.SearchFindsWordsOfRightToLeftLanguages
```

**Worktree HEAD.** The unit fixture's branch override hid a regression in branch discovery. The distribution test now builds a linked site with a fresh installed or published CLI process and clears the environment's branch and remote overrides for that process. It checks the generated URL contains the shared remote, the worktree's `package-test` branch and `index.md`. Verification passed on both installed frameworks and the published CLI. The old published CLI failed the new edit-link assertion. A second control reverted only the HEAD lookup, published the otherwise corrected CLI into a temporary directory and ran the same check. The build succeeded and the assertion failed. The diagnostic source change was restored.

```powershell
./test/VerifyToolPackage.ps1 -PackagePath ../DocFX-MV4/drop/package-test/docfx.0.0.0-packaging-test.nupkg -PublishDirectory ../DocFX-MV4/drop/publish-test
```

Both test fixes were committed locally as `a33a48908b4ef296a1689393a2a4f05939688256`. Apply the [worktree fix](linked-worktree.patch) and then the [review fixes](review-fixes.patch) to public DocFX commit `313077c44426d596596696a799f0d672bf347920` to reproduce the corrected source.

The fifth linked checkout was `../DocFX-MV5`. Before execution it had no tracked, ignored or untracked changes. Node modules, generated templates, CLI binaries, obj and package output were absent. Installed Preflight `1.0.4+8378608fa3c2d7c98e89f1adc880e449874b1cdf` validated the canonical definition and recommended all 24 checks across six changed files. This command started run `d6e85df5-feb8-4c83-86b8-293f0b6b65ee`.

```powershell
..\Preflight\verification\docfx\run-windows.cmd --base 9ea026a --non-interactive
```

## Five findings from Preflight 1.0.4

Run `d6e85df5-feb8-4c83-86b8-293f0b6b65ee` finalized with findings after 32m 38.31s. The 20 deterministic checks passed, including 35 template tests and 1,458 .NET tests with 13 project-defined skips. Architecture, correctness, simplification and test-quality returned completion with 25, 30, 34 and 29 successful command entries respectively in their stderr logs. Architecture and simplification reported no findings.

| Reported finding | Source inspection and control |
| --- | --- |
| Correctness, low — legal nested ref segments disappear from edit links. | `git check-ref-format refs/heads/feature/refs/heads/topic` accepted the branch. The previously published tool failed to render its expected URL. `GitUtility.ParseHead` now strips the outer namespace once. Five cases cover heads, remotes, tags, a custom namespace and detached HEAD. The compiled parser passed all five cases and the whole Docfx.Common.Tests project passed 181/181. Markdown, REST and metadata callers use this same parser through `TryGetFileDetail`. The corrected published CLI generated the exact nested branch target. |
| Test quality, medium — a cache with an obsolete DocFX format could be reused. | The Chromium test ages the persisted IndexedDB entry without changing its ETag, then requests a keyword that exists only in the old index. Temporarily removing the format-version comparison made the test fail with exit 2. |
| Test quality, low — overwriting Lunr's serialized version could go undetected. | The test reads the persisted Lunr version and checks the browser console for a mismatch during reload. Temporarily overwriting that version with DocFX's numeric cache version made the test fail with exit 2. |
| Test quality, low — the fixture stopped exercising servers without an ETag. | Only the cached index endpoint sends an ETag. The other real RTL search sites use ordinary untagged responses. Temporarily dropping search data for untagged responses made the test fail with exit 2 and no results for the expected Persian title. |
| Test quality, low — the expected URL could be present only in metadata. | The package verification script now checks the unique edit anchor and its exact href. In generated HTML, replacing only the anchor target left the former page-wide assertion true and made the revised assertion false. |

All changes were applied to the separate public DocFX diagnostic checkout and committed as `cc58fdd52c81b2c0aa981d9d443e7f8553a45059`. Its unmodified Chromium scenario passed in 13.95s. Each of the three independent mutation controls rebuilt the templates and reran the same method. The source and generated templates were restored between controls. The diagnostic worktree ended with no source changes.

```powershell
npm --prefix templates run build
dotnet test --project test/docfx.Tests/docfx.Tests.csproj -c Release -f net10.0 --no-restore -- --filter-method Docfx.Tests.RtlLanguageTest.SearchFindsWordsOfRightToLeftLanguages
```

Apply [the last public source correction](ref-and-cache-fixes.patch) after the first two patches to reproduce the six-file comparison against `9ea026a1653e34c92d63a6796812273cb127c2c3`. A fresh linked checkout at `../DocFX-MV6` showed only detached HEAD in `git status --porcelain=v1 --ignored -b`. The template dependencies, built templates, CLI binaries, intermediate output and package directory were absent. Installed Preflight `1.0.5+8378608fa3c2d7c98e89f1adc880e449874b1cdf` returned a valid definition and recommended all 24 checks on this comparison. These commands ran in the fresh checkout and started run `0d6e05db-1cf8-42cb-b99f-a1cdf241171b`.

```powershell
preflight validate --config ../Preflight/verification/docfx/docfx-windows.json --base 9ea026a --non-interactive
preflight plan --config ../Preflight/verification/docfx/docfx-windows.json --base 9ea026a --non-interactive
..\Preflight\verification\docfx\run-windows.cmd --base 9ea026a --non-interactive
```

## Cache-transition review and retry on 1.0.5

Run `0d6e05db-1cf8-42cb-b99f-a1cdf241171b` completed all 24 checks in 22m 39.79s. All deterministic checks passed. Four source-backed reviewers produced two simplification findings and three test-quality findings. The local browser opened the final Findings report and showed 24 checks and 79 links. The terminal result and both raw review outputs are retained. [Run record](MV-04.md)

The linked-worktree test already creates files relative to the working directory, so its explicit absolute-path conversion was removed. The cache fixture now mutates the indexed hit directly through its JSON properties. The separate focused Git test passed 1/1 and the revised Chromium search scenario passed 1/1 in 14.504s.

The cache test uses the existing Arabic site and marks only its search index endpoint with an ETag. It preserves untagged searches on the other three sites. A compatible cache returns the existing Arabic stemmed hit with the title from the current response. A stale format must rebuild and replace its stored record. A separate transition recreates the previous public writer's exact layout, with numeric DocFX format in Lunr's `version` and no `indexVersion`. It must index a word found only in the new response. A changed ETag must also pick up newly published content.

| Deliberate diagnostic regression | Actual Chromium result |
| --- | --- |
| Load a cached Arabic index before registering its pipeline. | Exit 2. The fresh worker never enabled search and Playwright timed out after 30s. |
| Accept the old writer's numeric `version` as a fallback. | Exit 2. Loading the incompatible old index prevented search from becoming ready. |
| Rebuild an obsolete index without replacing the IndexedDB record for its unchanged ETag. | Exit 2. The expected persisted format was 2 and the actual value remained 1. |
| Reuse the index after its response ETag changes. | Exit 2. The new query expected the updated title and returned no results. |
| Rebuild on a compatible cache hit. | Exit 2. The response had no matching Arabic term, so the fresh worker returned no titles. |
| Ignore the DocFX format when deciding whether to reuse the index. | Exit 2. The obsolete Arabic index returned a hit when the rebuilt current index should have returned zero. |
| Overwrite Lunr's serialized version with the numeric DocFX version. | Exit 2. Reloading the malformed search index left the search box disabled. |
| Discard search data when there is no ETag. | Exit 2. The untagged Persian query returned no results. |

For each control, only the worker in the separate diagnostic checkout changed. The template was rebuilt and the same test method executed. The original worker and assets were restored after the controls.

The corrections are local commit `1e579e729e9796dccc3b6bff0dbcde5535e94eb2`. Apply the [cache-transition test patch](cache-transition-tests.patch) after the other three public patches. The previously built 1.0.5 worktree `../DocFX-MV6` had a clean source status before switching to this commit. Existing ignored outputs were retained for this retry. The full unchanged definition reran preparation and all selected checks. The new comparison used the same six files against merge base `9ea026a1653e34c92d63a6796812273cb127c2c3`.

```powershell
git switch --detach 1e579e729e9796dccc3b6bff0dbcde5535e94eb2
git status --porcelain=v1 -b
preflight --version
preflight validate --config ../Preflight/verification/docfx/docfx-windows.json --base 9ea026a --non-interactive
preflight plan --config ../Preflight/verification/docfx/docfx-windows.json --base 9ea026a --non-interactive
..\Preflight\verification\docfx\run-windows.cmd --base 9ea026a --non-interactive
```

Preflight reported version `1.0.5+8378608fa3c2d7c98e89f1adc880e449874b1cdf`, validated the definition and recommended every check. The full invocation started run `11698c60-f704-45b0-91dd-bee3ac5eb7d6`.

## Worktree configuration and cache rollback

Run `11698c60-f704-45b0-91dd-bee3ac5eb7d6` completed all checks in 23m 43.73s. Architecture and simplification returned zero findings. Correctness found one incorrect edit link, and test quality found two missing regression cases. All three were checked against the source and running public CLI.

- An isolated real Git repository had `upstream` in the shared file and `origin` in the worktree file. With `extensions.worktreeConfig=true`, `git remote get-url origin` returned the worktree URL. If both files specified `origin`, Git returned the shared fetch URL first. Disabling the extension excluded worktree settings. The original published DocFX CLI failed the generated edit-link assertion with only a worktree-local origin. The corrected in-process configuration reader preserves ordinary repositories and reads the active worktree file after the shared configuration. No runtime Git executable is required.
- The installed-package fixture now includes a main HEAD that differs from the private HEAD. The corrected package assertion passed with the locally published packaging-test build. A separate diagnostic publish that deliberately preferred the shared HEAD failed the same assertion with exit 1.
- The browser test now checks a persistent format newer than the running tool after a rollback. Temporarily changing the version comparison from equality to greater-than-or-equal returned zero hits for the newly published keyword and failed the Chromium test with exit 2. The unmodified browser scenario passed in 14.219s. The complete Docfx.Common suite passed 186/186 and the project's formatting check passed for the changed C# files.

An initial diagnostic publish used the default version and failed the package fixture's version precondition. The project's own packaging version and output properties were then supplied to reach the intended link assertion. These commands were executed in the separate diagnostic checkout.

```powershell
dotnet test --project test/Docfx.Common.Tests/Docfx.Common.Tests.csproj -c Release -f net10.0 --no-restore
dotnet test --project test/docfx.Tests/docfx.Tests.csproj -c Release -f net10.0 --no-restore -- --filter-method Docfx.Tests.RtlLanguageTest.SearchFindsWordsOfRightToLeftLanguages
dotnet publish src/docfx/docfx.csproj -c Release -f net10.0 --no-restore --no-self-contained /p:Version=0.0.0-packaging-test /p:BaseOutputPath=bin/package-test/ -o drop/mv-worktree-config
./test/VerifyToolPackage.ps1 -PackagePath ../DocFX-MV6/drop/package-test/docfx.0.0.0-packaging-test.nupkg -Frameworks @() -PublishDirectory drop/mv-worktree-config
dotnet format docfx.slnx --no-restore --verify-no-changes --include src/Docfx.Common/Git/GitUtility.cs test/Docfx.Common.Tests/GitUtilityTest.cs test/docfx.Tests/RtlLanguageTest.cs
```

The changes were committed locally as `80c1bdf01f73dd96a8039f323c4581e370d23255` and archived in the [worktree configuration and rollback patch](worktree-config-and-rollback.patch). Its stable Git patch ID matched the local source commit. The verified diagnostic sources were restored after both negative controls.

The source-clean `../DocFX-MV6` checkout switched to this commit. Ignored build products were retained, and the full definition executed its preparation steps again. Installed CLI `1.0.5+8378608fa3c2d7c98e89f1adc880e449874b1cdf` validated and recommended all 24 checks over the same six-file comparison. This command started run `1a804dd3-990f-4203-9341-4c3c2a9fa37c`.

```powershell
..\Preflight\verification\docfx\run-windows.cmd --base 9ea026a --non-interactive
```

## Native Git config and persisted search checks

Run `1a804dd3-990f-4203-9341-4c3c2a9fa37c` finished in 24m 08.06s. Architecture found an empty preferred URL blocked a usable remote. Correctness found quoted remote URLs and commented extension sections could remove or misdirect edit links. Simplification identified unnecessary key/value parsing. Test quality independently found the missing commented-header fixture, along with two missing assertions about persisted cache state.

The next public correction is `a521c5c3ce2c9fce88cdd676fa695db6c837db75`. Its [patch](scoped-remotes-and-persistence.patch) follows the preceding public patches. Its stable patch ID matched the local commit. Docfx.Common's resolved runtime dependency graph contained no managed Git configuration reader. The target now uses Git's config reader for discovered repositories, filters the returned entries to repository and worktree scope, and preserves the order of usable URLs. The old in-process reader remains available when Git cannot start. The published-tool fixture verifies this path in a child process with an empty search path. The installed-tool fixtures exercise Git's own configuration parsing. No user or machine environment was modified.

The independent comparison used real published DocFX binaries and separate generated sites.

| Case | Previous published CLI | Corrected published CLI |
| --- | --- | --- |
| Quoted local origin with a plain shared upstream | Generated no edit anchor. | Generated `https://github.com/example/site/blob/topic/index.md/#L1`. |
| Comment after `[extensions]`, plain local origin and shared upstream | Generated `https://github.com/example/upstream/blob/topic/index.md/#L1`. | Generated `https://github.com/example/site/blob/topic/index.md/#L1`. |
| Empty preferred origin | The new focused test failed with one failed and six passing cases. | An empty or whitespace-only origin falls back to the shared remote. |

The data-driven Git suite also exercised repeated remote sections and URLs, duplicate extension keys, bare and disabled options, shared-origin precedence and quoted URL punctuation. All 190 Docfx.Common tests passed. Both real installed frameworks handled the quoted, commented configuration and the separately published executable built its site with Git unavailable. The formatting check passed.

The Chromium scenario now reads the stored record after each incompatible-cache rebuild and after publication. Its saved ETag must match the actual HTTP response, its format marker must match the current DocFX version and Lunr must retain its own serialized version. The unchanged worker passed in 13.848s. Two independent worker mutations failed the same test with exit 2. One left the legacy record on disk after a successful in-memory upgrade. The other persisted the previous ETag after publishing a new index, and the actual and expected response tags differed. Both mutations were restored.

The next full comparison retained the same six files and common base. Git showed clean detached source at `a521c5c3ce2c9fce88cdd676fa695db6c837db75` in the reused `../DocFX-MV6` worktree. Installed CLI `1.0.5+8378608fa3c2d7c98e89f1adc880e449874b1cdf` validated the unchanged definition and recommended all 24 checks. Run `d771af8f-2211-4d19-907a-e771d274b373` started with the same invocation.

```powershell
..\Preflight\verification\docfx\run-windows.cmd --base 9ea026a --non-interactive
```

## Git process isolation and cache reload

Run `d771af8f-2211-4d19-907a-e771d274b373` finalized with seven findings. Architecture and correctness independently reported that inheriting `GIT_CONFIG` can change the edit-link result. Simplification identified two existing operations the new source could reuse. Test quality identified the need to check actual cached terms on a second worker, exclude a conflicting global remote, and prove each packaged tool's fallback path.

A diagnostic installed-tool build previously lost its edit anchor when `GIT_CONFIG` pointed at the checkout's own configuration. The corrected public CLI removes only Git's repository-local overrides from the child, as listed by installed `git rev-parse --local-env-vars`. It retains isolated global and tracing configuration. The C# reader resolves the worktree path once, and the unit fixture uses the project's existing directory helper. All 190 tests in Docfx.Common passed and formatting passed.

Actual published CLI comparisons used separate public temporary sites. With `GIT_CONFIG=NUL`, the previous tool generated no link. With `GIT_COMMON_DIR` set to another temporary repository it linked to that repository. Inherited invalid command-count or parameter configuration selected the shared upstream fallback. After the correction all four cases generated the intended worktree-origin URL. No global setting changed.

The package fixture now runs three site builds through each .NET 10 installation, .NET 11 installation and standalone publication. These nine cases cover an enabled worktree origin, a disabled worktree origin with a conflicting global origin, and a supported shared-remote fallback with Git absent from the child. Distinct Git trace files prove when the actual executable ran. Separate output directories prevent one build from satisfying another's assertion. The complete package/PDF script passed. A diagnostic binary allowing global remotes generated a link to the unrelated global repository and failed the script with exit 1. A second binary that discarded fallback remotes lost the edit link in the Git-unavailable case and failed with exit 1.

The Chromium test now removes the fresh term from the served document, preserves the ETag and queries the term again from another worker after each cache rebuild. Its positive run passed in 14.877s. A deliberate worker change updated cache metadata while retaining the old terms after publication. The new worker returned no titles instead of the expected updated title and the test exited 2. All diagnostic changes were restored before committing.

The corrected source is `d4a5b348b014e2a638b1ea35a74fe317341b1875`. The [last patch](git-environment-and-reload.patch) matched the local commit's stable Git patch ID. All seven archived patches reconstructed the source's exact Git tree from the public upstream commit. [Ordered patch chain](runs.md#reproduce-the-local-target)

On the clean source checkout, the installed command validated the same definition and comparison. A four-review run started as `f65831fe-26e9-4d20-a280-fcfad216a2ed` before committing time to the next complete matrix.

```powershell
preflight agentic --config ../Preflight/verification/docfx/docfx-windows.json --base 9ea026a --non-interactive
```

### Windows Git output and subprocess fallback

The four-review run `f65831fe-26e9-4d20-a280-fcfad216a2ed` completed in 11m 24.83s. Architecture and correctness reproduced the same UTF-8 problem on Windows. Simplification reported zero findings. Test quality identified three missing failure controls.

A process using console code page 437 read the old published tool's repository URL as `https://github.com/example/Cr├¿me-µ╕¼Φ⌐ª`. The corrected tool read `https://github.com/example/Crème-測試` from the same Git configuration. Git's UTF-8 stdout now has an explicit decoder. The test restores its console encoding in a finally block and runs in a collection with parallelization disabled. Removing only the decoder made the new Unicode row fail while the other ten rows passed.

The configuration test loads an actual included file. Disabling Git's include processing returned the shared URL and failed the test. A package site also supplies an unrelated valid `GIT_COMMON_DIR` containing a foreign remote. Allowing that variable into the child generated a link to the foreign repository and failed the script. A fourth site has malformed local worktree configuration. Git's own trace recorded exit 128, and the CLI generated the expected link from the valid shared configuration. Deliberately treating nonzero exit as an empty successful result removed the edit link and failed the script. A malformed global configuration exited before Git initialized tracing, so the final fixture uses the worktree configuration.

In the disposable diagnostic checkout, these commands verified the restored positive controls. All 191 Docfx.Common tests passed. All 12 package-site builds completed across both installed frameworks and the standalone published tool. Formatting passed.

```powershell
dotnet test --project test/Docfx.Common.Tests/Docfx.Common.Tests.csproj -c Release -f net10.0 --no-restore
./test/VerifyToolPackage.ps1 -PackagePath drop/mv-env-package/docfx.0.0.0-packaging-test.nupkg -PublishDirectory drop/mv-utf8-publish
```

The eight saved patches reconstructed tree `245f00dbf50fbd6295b2ed5deae46dee2c081269`. The clean official checkout moved to commit `1871fde9954ff1739752c3d794c7ec81a92c8819`. Installed 1.0.5 validated the same external definition and base, then started the four-review run `32737dd0-5933-45ec-8aed-74be9e49f198`. [Ordered source patches](runs.md#reproduce-the-local-target)

### Ordinary checkouts and compact shared URLs

Focused run `32737dd0-5933-45ec-8aed-74be9e49f198` finished in 10m 07.39s with two findings. Architecture and simplification reported zero. The offline browser showed Findings, 24 panels, a stylesheet and 37 links. [Run records](runs.md#focused-reviewer-runs)

For correctness, a real `git init` repository had its object store moved outside `.git` and was opened with a child-only `GIT_OBJECT_DIRECTORY`. Git reported a valid worktree and the configured origin. The previously published DocFX assembly returned no source metadata. A focused common test failed with expected `https://github.com/example/external-store`, actual null and exit 2. Native Git lookup now runs only when a linked worktree has a `commondir` file. The corrected published assembly returned the expected origin on the same external-store fixture, with no Git trace because the ordinary path did not launch a subprocess.

For test quality, a real `git worktree add` fixture used `url="https://github.com/example/quoted" # Remote` in the shared Git config. Git read the expected value. With Git absent from that child process's PATH, the previous DocFX assembly returned no source metadata. Changing the package site's shared config to the compact quoted form also made the original published CLI lose its Edit this page link, exiting 1. The shared-file reader now recognizes compact and quoted URL assignments, preserves comment characters inside quotes and ignores comments after a value. The corrected assembly produced the expected URL with Git unavailable.

The complete common test project passed 193/193 tests in 7.790s. This includes all existing linked remote, included configuration, UTF-8 and ordinary URL cases. The new ordinary controls exercise both a standard remote and a compact quoted URL containing `=` and `#`.

The new package, both installed framework tools and standalone publish passed all 12 site cases with compact shared URLs. Formatting also passed. Diagnostic logs are `../Preflight-MV-DocFX-Diagnose/drop/mv-ordinary-pack.log`, `mv-ordinary-publish.log` and `mv-ordinary-sites.log` in the same directory.

```powershell
dotnet pack src/docfx -c Release --no-restore -m:1 /p:Version=0.0.0-packaging-test /p:BaseOutputPath=bin/package-test/ -o drop/mv-ordinary-package
dotnet publish src/docfx -c Release --no-restore --no-build --no-self-contained -f net10.0 /p:Version=0.0.0-packaging-test /p:BaseOutputPath=bin/package-test/ -o drop/mv-ordinary-publish
./test/VerifyToolPackage.ps1 -PackagePath drop/mv-ordinary-package/docfx.0.0.0-packaging-test.nupkg -PublishDirectory drop/mv-ordinary-publish
dotnet format docfx.slnx --no-restore --verify-no-changes --include src/Docfx.Common/Git/GitUtility.cs test/Docfx.Common.Tests/GitUtilityTest.cs
```

Installed 1.0.5 validated clean `57362cf993837fae22f619d6b94cfe9cf32afc9d` on `../DocFX-MV6`. The same four-review command against `9ea026a` started run `908b1d3c-1213-41c6-86dd-0dc5df49d1ec`.

### Git sections and ETag-less sites

Run `908b1d3c-1213-41c6-86dd-0dc5df49d1ec` completed all four reviews in 11m 36.71s. Architecture and correctness identified different valid Git section headers. Git returned the configured URLs for a remote name containing an escaped quote and for a section with a fetch setting on the same line. The prior shared-file reader returned both URLs. The candidate's published assembly returned no metadata in both cases. One targeted row failed on the escaped name, then two more failed on same-line settings. The corrected reader recognizes the closing bracket independently of settings or comments that follow it. Fresh processes of the corrected published CLI returned both expected URLs. The simplification finding removed a redundant match-success check because a failed match already supplies an empty capture.

Test quality identified three gaps. The ordinary package fixture reuses the existing foreign repository as a real non-bare checkout with its own `.git` directory. It builds the same source with Git on PATH, checks the precise edit URL and expects no Git subprocess trace. The old CLI generated the page and failed this assertion with `Unexpected Git execution for _site-ordinary` and exit 1. All 15 corrected package-site cases passed, five each for the two framework installs and standalone publish. A separate control retained the trailing comment in an origin name. The fixture now places a different upstream remote first, so the test failed with the wrong upstream URL. After restoring the parser all 196 common tests passed.

The multilingual site also builds a document with an English word absent from the previously cached Arabic site. A fresh browser worker must find it when the multilingual site supplies no ETag. The initial positive Chromium run passed in 16.771s.

A temporary diagnostic worker treated a missing ETag as a match and loaded the saved Arabic index. After rebuilding the templates with Node 24.11.0, Chromium failed on the site-specific word with expected `["شروع به کار"]`, actual `[]` and exit 2. Restoring the worker, rebuilding the templates and rerunning Chromium passed in 13.836s. Formatting passed. In the diagnostic checkout the evidence includes `drop/mv-etag-negative.log`, `drop/mv-comment-negative.log`, `drop/mv-ordinary-trace-positive.log`, `drop/mv-sections-final-sites.log` and the surrounding package and template build logs.

The corrected source is `6b57fd63267e25690fb3d5bd1026e6daf655027c`. All ten saved patches reconstructed its exact tree. Final package verification passed all 15 site cases after the test fixture cleanup. Installed 1.0.5 validated the clean source in `../DocFX-MV6`, then started four-review run `81f1c6d9-5823-4777-8509-6272afb28cbf` against the original base.

### Snapshot comparison and large diffs

At `313077c`, the public Windows workflow builds and tests the solution for net10.0. It adds net11.0 solution tests on Ubuntu only. The snapshot project marks itself unavailable on net10.0 and its sample tests require net11.0. The six retained Windows verification checkouts reported zero changed files after the earlier runs. Earlier canonical records also showed clean starting source. They did not enforce build-server snapshot comparison or execute the net11.0 snapshot project.

A supplemental diagnostic ran `$env:BUILD_SERVER='true'` and `dotnet test --project test/docfx.Snapshot.Tests/docfx.Snapshot.Tests.csproj -c Release -f net11.0 --no-restore` on Windows from clean `6b57fd6`. Three tests passed, one skipped and one failed in 2m 43.781s. `SamplesTest.Seed` reported 228 received comparison entries including generated models, views and PDF summaries. The checkout stayed clean. The full log is `../Preflight-MV-DocFX-Diagnose/drop/mv-strict-snapshots-net11.log`. This supplements the project-defined Windows matrix; that matrix builds the distribution for both frameworks.

The updated pipeline sets `BUILD_SERVER=true` for solution tests to enforce strict snapshot comparison on target revisions where those tests execute. Its SHA-256 is `C3FB3DD9D39D9B36C4B39A32DFE7337A4ABF8E93B77320049F71957518C32557`. The updated reviewer supplies a full file inventory and instructions for reading the exact Git comparison in chunks when an inline prompt exceeds 64 Ki characters. Its SHA-256 is `C6DCAE7BD94514784EA5B050333DD3509FD8DD8ECE64A8C9C4F7CB680D315B49`. The corrected target's small comparison retained its inline prompt. Earlier hashes and run evidence are preserved in the [run history](runs.md).

### Mixed Git values and separate repository metadata

During `81f1c6d9-5823-4777-8509-6272afb28cbf` the pipeline and reviewer changed. Preflight finalized the record as stale with exit 2. All four review processes had completed and supplied raw evidence. The offline report displayed Stale, 24 check panels, a stylesheet and 37 links.

Architecture and correctness independently reported a URL with quoted and unquoted segments. A real site on branch main used `url = https://"reader"@github.com/example/project.git`. Git read the decoded value. With Git absent, the prior published CLI generated `https://github.com/example/project/blob/main/index.md/#L1`. The candidate omitted the edit link. The corrected published CLI generated the original working link on the same site. An ordinary-checkout unit row also failed with expected `https://github.com/example/mixed`, actual null, and passed after correction. The shared-file reader keeps plain URLs and returns the raw value when it cannot decode the assignment. The corrected decoder agreed with installed Git on all four checked mixed-segment, quoted comment-marker, escaped backslash and escaped quote values. The simplification finding reduced stored remote names to the distinction the caller needs for origin preference.

Test quality identified two distinct package checks. The shared-config case now obtains its only upstream URL through Git's include processing. A separate working tree also has a `.git` file pointing to a metadata directory with its own HEAD and no commondir file. Its expected link contains the `separate-topic` branch. All 18 site builds passed through the .NET 10 and 11 installations and the standalone CLI. [Run artifacts and comparison](runs.md#focused-reviewer-runs)

Two deliberate regressions each failed the updated package script with exit 1. Discarding Git's successful remote list unless it contained origin made the fourth built site lose its included upstream. Looking for HEAD under the working directory's .git whenever commondir was absent made the separate-git-dir site lose its edit link. Restoring the sources passed 197/197 common tests in 8.735s. Logs in the diagnostic checkout include `drop/mv-included-negative-site.log`, `drop/mv-separate-negative-site.log`, `drop/mv-mixed-negative.log` and `drop/mv-separated-sites.log`. Formatting passed. The eleven public patches reconstructed the exact tree for `9ca4e2ec2a796dfa5e46976d8950115fb92de6bb`.

On clean `9ca4e2e`, installed 1.0.5 validated the strict definition and recommended all 24 checks for the same six changed paths and merge base. The four-review command started run `d256d794-e878-4906-a53a-f07b2a05ee65`.

### Continued settings, detached worktrees and blank remotes

The strict four-review run `d256d794-e878-4906-a53a-f07b2a05ee65` finished with three findings. Architecture and simplification returned zero. The correctness reviewer supplied a continued push URL whose next physical line began with `url=`. Git reported the fetch URL as `https://github.com/example/right`. With Git absent, the earlier published DocFX CLI rendered the correct edit link, while the candidate generated a link to `example/wrong`. Two focused tests failed before correcting the line reader. The corrected published CLI rendered `https://github.com/example/right/blob/main/index.md/#L1` from the same site. The test project also verifies that comments and escaped trailing backslashes do not consume the following setting. Git confirmed those cases directly.

The package suite now checks a raw 40-character detached commit in a linked worktree's HEAD. The direct file-reader test verifies the first nonblank remote remains available when origin is explicitly empty.

Accepting every syntactically valid URL assignment, including a blank value, failed only the new blank-origin row. The other ten rows passed. A published CLI that accepted only symbolic references built the detached site successfully but lost its edit link, causing the fourth package case to fail with exit 1. Restoring the source passed all 202 common tests in 10.481s and all 21 package sites. The focused origin cases passed 11/11. Formatting passed. Diagnostic evidence includes `drop/mv-continuation-negative.log`, `drop/mv-blank-assignment-negative.log`, `drop/mv-detached-negative-site.log` and `drop/mv-detached-sites.log`.

All twelve public patches reconstructed tree `2f3617922ffc0572711cd8ce480b15e9d0437248` at `e1b6b1dbeb7dd433bf46e294273c0ba13f557935`. The official checkout was source-clean before validation, planning and the complete Windows launcher invocation.

The complete strict run uses installed `1.0.5+8378608fa3c2d7c98e89f1adc880e449874b1cdf`, base `9ea026a1653e34c92d63a6796812273cb127c2c3` and run ID `6d51cb39-6821-4eef-9b89-a03be0b4b526`.

```powershell
..\Preflight\verification\docfx\run-windows.cmd --base 9ea026a --non-interactive
```

### Strict full-run findings

Run `6d51cb39-6821-4eef-9b89-a03be0b4b526` completed all 24 steps with exit 1 in 26m 57.56s on `e1b6b1d`. All 20 deterministic checks passed. The four completed reviews returned five findings, and source status remained clean. [Full result and report inspection](MV-04.md)

A real ordinary checkout placed an upstream remote before an origin with a quoted subsection escape. Native Git reported `example/docs` for origin. The historical published DocFX tool rendered a link to that repository. The intermediate tool rendered `example/fork` instead. The corrected published CLI restored the original visible link. A focused test failed on that same wrong URL, while the case containing an actual literal backslash remained correctly distinct.

Both browser-test simplifications were valid under execution. The test now reads and writes generated JSON through the same project API. The version and publication cases share their rebuild and persisted-keyword assertions. Each still runs its own fresh worker. The browser test also serves a stable ETag for default-language search, clears the matched terms and changes the title. A worker restricted to restoring caches only when configured languages were present returned no results. The restored worker found the expected updated title in 15.261s. Formatting passed. The browser-only changes were committed separately at `e903389a02c14b35301807be4fae02115c99c97c` so the independently evaluated public release history can use the same controls.

The package fixture now supplies a missing `GIT_OBJECT_DIRECTORY` to each public tool child. In a real linked checkout, Git returned the worktree origin without this override and exited 128 when it inherited the invalid directory. Removing only that variable from DocFX's Git cleanup made the third generated package site lose its edit link and fail the script. Restoring the source passed all 204 common tests in 9.858s. The diagnostic package log is `drop/mv-object-negative-site.log` and the detailed browser failure is `drop/mv-default-cache-negative.log`.

All 21 distribution-site builds passed with the object-directory override present. The fourteen-patch chain reconstructed tree `d77c0339c3431fc6f265a689392cac24e78ef1ff` at `cc1d30e818a40e5f2262259649611af38d7433a5`. Installed 1.0.5 validated the strict definition and started full run `e3a3722d-ebea-460f-8316-9ba1b944cc10` on the clean linked checkout with the same Windows launcher and original comparison.

### Spaced Git paths and decoded local remotes

The run finished in 27m 39.44s with exit 1. All 20 deterministic checks passed. Architecture, correctness and simplification each reported zero findings. Test quality identified three missing inputs. All four reviewers confirmed completion and their transcripts recorded 72, 77, 33 and 53 successful commands. The terminal checkout was clean. [Step records and report paths](runs.md#artifact-paths)

In the diagnostic checkout, the package fixture now deliberately places its linked Git metadata under `site checkout`. A temporary build joined Git arguments without quoting paths. The installed package generated a shared `example/upstream` edit link where the worktree-specific `example/site` link was required. The unchanged application passed the complete package script with all 21 distribution-site builds. The logs are `drop/mv-space-negative.log` and `drop/mv-space-positive.log`.

The direct config test now uses a mixed-case `[ReMoTe "origin"]` section and checks a quoted, backslash-escaped Windows path against its decoded value. Removing case-insensitive section matching and returning the raw escaped URL failed exactly those two cases. The restored implementation passed all 205 common tests in 8.251s. The logs are `drop/mv-git-fixtures-negative.log` and `drop/mv-git-fixtures-positive.log`. The formatter passed for the changed C# test.

The fix changes two public test files. The [saved patch chain](runs.md) reconstructed the complete source of `bb3897ba69c164ef31d01cefeb7d8798ce2e2731`. Installed 1.0.5 validated the definition and selected all 24 checks for the original six-file comparison. The linked worktree started the same full Windows command on clean source.

### Generated edit links and global-only configuration

Run `25a0eaab-740f-4dd3-8263-d05104ffec24` finished all 24 checks in 28m 40.63s. The 20 deterministic checks passed. Architecture and simplification had no findings. Correctness reported two incorrect edit links and test quality reported one missing package case. All four reviewers confirmed completion. The CLI exited 1 and the terminal checkout was clean. [Artifact layout](runs.md#artifact-paths)

The published CLI built the same linked documentation checkout twice. Native Git reported `https://github.com/example/site?name=a=b#tag` as its active origin. With Git available, the generated link placed the document path after `#tag`, so the browser requested only `/example/site`. With Git absent, the page linked to `example/upstream` instead. The generated pages and logs are under `../Preflight-MV-DocFX-Diagnose/drop/mv-linked-links-016d0751307044fa818580c08f9b41fc/`.

The rendering fix strips the query and fragment from HTTP repository addresses before appending a document path. Git metadata retains the full address. The no-Git fallback reads enabled worktree settings after shared settings. It omits the edit link when an unresolved include could select another repository. Both corrected pages linked to `https://github.com/example/site/blob/feature/index.md/#L1`. The outputs are under `../Preflight-MV-DocFX-Diagnose/drop/mv-linked-links-d8df3e89bdbd4500ad83036cdff90aa4/`.

The public package fixture also builds a linked checkout with a global origin and no repository remote. A diagnostic package used a global remote only when repository remotes were absent. Its generated page failed the new no-link assertion. The log is `drop/mv-globalonly-negative.log`. All 35 template tests passed after the rebuild and lint checks. The package verifier now runs ten sites through each of the .NET 10 and .NET 11 tools and the standalone CLI.

The final common suite passed 205 tests in 12.757s. Formatting passed. A diagnostic pack that overlapped a solution test build produced an executable requesting `Docfx.Common` version 1.0.0.0 while packaging the 0.0.0.0 assembly. A sequential `dotnet build src/docfx -c Release --no-restore --no-incremental -m:1 /p:Version=0.0.0-packaging-test /p:BaseOutputPath=bin/package-test/` followed by `dotnet pack --no-build` and the matching publication rebuilt the distribution. The installed full pipeline runs the solution and package workloads sequentially.

Six additional sites used the rebuilt standalone executable with Git absent. A bare flag, a quoted mixed-case flag and a nonzero decimal selected the worktree origin. An absent flag and a final `off` after an earlier `yes` selected the shared remote. A numeric form outside the direct reader's supported forms produced no edit link. The log is `drop/mv-config-values-evidence.log`. Public commit `70fad09a05f15db800bd21a1305ed94a7c88f927` includes the common template used to render the generated link. All sixteen retained patches reproduced its tree. [Patch sequence](runs.md)

### API clone suffixes, optional includes and isolated Git scopes

Strict run `7ed3f7f1-8331-4137-b01f-adc31e068bf8` finished in 32m 55.69s with six findings. All 20 deterministic checks passed, including all 30 distribution sites. All four reviewers completed. The terminal checkout was clean. [Canonical and offline report observations](MV-04.md)

The API page source helper produced `/repo.git/blob/` when a clone URL ended in `.git?name=a=b#tag`. Its existing public test entry point failed on the added case. Removing the clone suffix from the parsed path restored `/repo/blob/`. The shared template also generated `.git//blob/` for a trailing slash before the query. The corrected package tests that complete URL as well as a fragment-only URL. A query-only template mutation sent the fragment-only request to `/example/site.git/` instead of the document. The logs are `drop/mv-api-clone-negative.log` and `drop/mv-fragment-control.log`.

Native Git interpreted `0x1` as true and the older no-Git CLI omitted its edit link. The corrected fallback accepts Git's signed 32-bit forms, including octal, hexadecimal and binary size suffixes. Tests also check invalid digits and overflow. The no-Git package fixture checks the hexadecimal origin. When an optional include file was absent, the previous binary lost the direct remote and the corrected binary generated the expected source link. See `drop/mv-optional-include-negative.log` and `drop/mv-optional-include-positive.log`.

The package test isolates system and global configuration in two separate child processes. A diagnostic package that accepted system scope failed only after the global-only case passed. Removing the invalid-setting guard generated an upstream URL for `maybe`. The corrected executable omitted that link, chose the worktree origin for `0x1` and chose the shared remote for `0x0`. The logs are `drop/mv-system-scope-negative.log`, `drop/mv-invalid-setting-negative.log` and `drop/mv-invalid-setting-positive.log`. All 214 common tests passed in 10.883s and all 35 template tests passed after build and lint. Formatting passed.

The installed CLI validated the unchanged definition and selected all 24 steps from the original base. The seven-file comparison includes the common rendering template. Seventeen patches reproduced the exact tree of `dde13fedab54bd8dd71cbbebc249aaae5bf1e78a`. [Patch sequence](runs.md)

### Provider paths, branch characters and legacy origin sections

Run `b8abec18-cfb9-4fcd-9a99-df7e0b597b50` finished all 24 checks with six findings and exit 1 in 30m 36.48s. The strict solution passed 1,496 tests with 13 project skips. All 42 package sites passed. The four reviewers confirmed completion, issued 90, 27, 33 and 34 successful commands and left the worktree clean. [Exact report and logs](runs.md#artifact-paths)

The existing template preserved the Azure Repos name `docs.git`; the API generator removed its suffix. The new provider-specific API assertion failed, then passed when the renderer preserved the Azure repository name. A real linked checkout on the valid branch `feature/issue#42` generated a truncated browser path. Encoding the segments produced the expected `/blob/feature/issue%2342/index.md/#L1` link. Raw repository and branch metadata remain available to callbacks. The logs are `drop/mv-provider-negative.log`, `drop/mv-provider-positive.log`, `drop/mv-branch-character-negative.log` and `drop/mv-branch-character-positive.log`.

Native Git reads `[remote.OrIgIn]` as `remote.origin`. Without Git, the prior DocFX binary linked to the shared upstream. The corrected binary linked to the worktree origin. A diagnostic child with both external configuration files empty still generated no link, but the new trace assertion rejected its unsuccessful Git query. A variant that restricted HTTPS cleanup to GitHub left the Azure document query inside the remote fragment. The corrected shared template exposed the document query to the browser. The logs are `drop/mv-dotted-negative.log`, `drop/mv-dotted-positive.log`, `drop/mv-scope-trace-negative.log` and `drop/mv-provider-template-control.log`.

The fallback can return the parsed remotes based on the existing include and setting flags alone. The complete common test suite passed 216/216 in 8.131s and formatting passed. Templates built and passed lint and 35/35 tests. The saved eighteen-patch chain reproduced public candidate `95015008d2aee52559e07c73647f6edeb7982e34` exactly. [Patch sequence](runs.md)

### Azure source links and inherited Git configuration

Run `5a1302d5-c934-4faa-a0c7-f0cd65daa060` completed all 24 checks in 31m 49.27s. The eight findings from the four source reviews covered six issues. Architecture and correctness both identified Azure commit detection. Correctness and test quality both identified a numeric contribution branch. [Exact report and logs](runs.md#artifact-paths)

The previous standalone binary generated `path=src%5CWidget.cs` and a `GC` version for a valid branch containing `@` and 38 hexadecimal digits. The managed-reference fixture checks the actual View Source anchor. The corrected binary produced `path=src/Widget.cs` and a `GB` branch version. A 40-character string of nonhexadecimal letters also remains a branch in the .NET API. A numeric override previously failed the site build in JavaScript's `split`. The corrected package renders `/blob/123/index.md/#L1`. See `drop/mv-managed-provider-negative.log`, `drop/mv-managed-provider-positive.log`, `drop/mv-numeric-branch-negative.log` and `drop/mv-numeric-branch-positive.log` in the diagnostic checkout.

The source-link mapper and Git URL generator now share the existing per-segment URI escaping behavior. Both project suites passed: 217 common tests and 338 .NET metadata tests with one project skip. Their logs are `drop/mv-shared-uri-Docfx.Common.Tests.log` and `drop/mv-shared-uri-Docfx.Dotnet.Tests.log`. Removing template path escaping in an in-memory control truncated the browser's Azure document query to `docs/Part `. Restoring it located `docs/Part & notes.md`. The package fixture also builds and inspects that page. See `drop/mv-azure-file-control.log`.

A diagnostic net10.0 package that left `GIT_CONFIG_COUNT` in the child environment lost the Edit this page link when its inherited value was `not-a-number`. The test used an included repository remote to require successful Git resolution. The intended assertion failed after the site build reported success. See `drop/mv-inherited-count-build.log`, `drop/mv-inherited-count-pack.log` and `drop/mv-inherited-count-negative.log`.

The corrected package built 54 HTML sites and three PDFs using `pwsh -NoProfile -File test/VerifyToolPackage.ps1 -PackagePath drop/mv-complete-links-package/docfx.0.0.0-packaging-test.nupkg -PublishDirectory drop/mv-complete-links-publish`. All checks passed. The log is `drop/mv-complete-links-sites.log`. Installed Preflight 1.0.5 validated the unchanged definition and selected all 24 checks across nine changed paths at `b7a8f7ca3fa706291aa3271af805b928b6f520ab` against `9ea026a1653e34c92d63a6796812273cb127c2c3`. An independent Git tree reconstruction matched all nineteen patches. [Patch sequence](runs.md)

### Final linked run disposition

Run `97d758b5-a423-4aea-a4a2-46968bc37b11` finished with seven findings on the reproducible public candidate `b7a8f7c`. All 20 deterministic checks passed, and correctness returned zero findings. All four reviewers inspected source and confirmed completion. The linked candidate remains available unchanged. Its remaining findings concern DocFX implementation and test coverage. They do not block the independent onboarding or fresh setup evidence. [Run result](MV-04.md)

| Finding | Source check and disposition |
| --- | --- |
| Architecture, shared formatter | Both renderers classify Azure commit IDs and encode paths. The JavaScript template and .NET API already had separate formatting contracts for provider overrides, self-hosted remotes and GitHub line anchors. Sharing a formatter through the Jint template API is a broader DocFX refactor. Deferred. |
| Simplification, path separators | `SourceLinkMap.cs:199` normalizes backslashes before splitting the path. Splitting on both file separators would preserve empty segments and could avoid the conversion. Branches use separate URL path semantics. Deferred. |
| Simplification, dotted origins | `GitUtility.cs:283` lowercases a dotted subsection before comparing it with `origin`. A case-insensitive comparison could avoid that conversion. Quoted subsections still require exact comparison after decoding. Deferred. |
| Test quality, Azure commit detection | A Node control ran the actual template with both anchored and unanchored regexes. The installed fixture's 38-character hex run yielded `GB` with both. A 40-character run yielded `GC` with the unanchored regex and `GB` with the candidate. The package test misses this narrower regression. Open. |
| Test quality, GitHub contribution link | The current template generated `/new/feature/issue%2342/apiSpec/new`. The installed conceptual fixture checks the separate `/blob/` route. Coverage for the contribution route is open. |
| Test quality, Bitbucket link | The current template generated `/src/feature/issue%2342/index.md`. The package tests exercise GitHub and Azure. Coverage for a Bitbucket branch containing a fragment character is open. |
| Test quality, wildcard Source Link filenames | `GetPdbSourceLinkUrlWithConfiguredExclusions` uses mixed separators and ordinary filenames. A name such as `Part #1.cs` would distinguish URL escaping from separator normalization. The missing regression case is open. |

The report and raw finding files preserve the reviewers' original wording. The linked scenario has no zero-findings result. [Exact artifact paths](runs.md#artifact-paths)
