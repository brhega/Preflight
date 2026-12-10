# MV-04 · Released DocFX page direction

This run exercises the documented right-to-left page support of DocFX v2.82.0 in an ordinary public clone. The .NET builder determines text direction from the page and language metadata. The modern web template consumes that metadata to select the stylesheet and render code and API identifiers. The release includes unit tests, generated HTML tests and end-to-end Chromium tests for these contracts. The same installed Preflight 1.0.5, [24-step Windows definition](docfx/docfx-windows.json), strict snapshot setting and four independent [project rules](docfx/rules/) apply here. [Upstream implementation and tests](https://github.com/dotnet/docfx/commit/c64d62a)

## Regression baseline

In `../Preflight-MV-DocFX-Direction`, local commit `881c0b6baa5544f9154fb42608fa915fbb590031` reproduces a mixed-version installation. Ten producer and template source files use their genuine pre-feature versions from public commit `d31ef354109b8bd13ef7d76f6989f0538a0f98dd`. These comprise the .NET metadata integration and resolver, template build, two token files, modern layout, two API partials and the direction stylesheet. All tests are the release's original files. The correction restores the exact published implementation, with 279 insertions and 11 deletions across those ten source files.

The baseline is reproducible starting from tag `v2.82.0` (`313077c44426d596596696a799f0d672bf347920`), then using the prior revision for these paths:

```text
src/Docfx.Build/DocumentBuilder.cs
src/Docfx.Build/TemplateProcessors/TemplateModelTransformer.cs
src/Docfx.Build/TemplateProcessors/TextDirection.cs
templates/build.js
templates/modern/layout/_master.tmpl
templates/modern/src/direction.css
templates/modern/partials/class.header.tmpl.partial
templates/modern/partials/class.tmpl.partial
templates/default/token.json
templates/default(zh-cn)/token.json
```

The older components compiled with the original frontend dependencies. All three release HTML integration tests then failed. Persian pages contained `<html lang="fa">` and the test expected `<html lang="fa" dir="rtl">`. The invalid direction test received zero diagnostics and expected one. The compiled test runner repeated all three failures in 5.469 seconds, exit 2. Full transcript: `%TEMP%\Preflight-DocFX-881c0b6-page-direction-negative.log`, SHA-256 `680916FCC68462FAC2F23F34B0A468936AE09D2AA0E05706650F61B16D01294C`.

## Release restoration

Local commit `d35238d82d0124f0cd3d7ac69a915340d55edc2e` reverted the complete regression. The complete Git tree `1fee98c8f73f346942371c13f3b97d39c96f9417` matched the public release tag exactly. Git status was clean. The installed planner selected all 24 checks, including the real .NET suite, template build, TypeScript and browser tests, both production site builds, distribution tests and all four source reviews. The independent rules received the full ten-file correction. No source file or check was excluded.

```powershell
../Preflight/verification/docfx/run-windows.cmd --base 881c0b6baa5544f9154fb42608fa915fbb590031 --non-interactive
```

Run `578e0eab-e8f1-4e2a-83dd-140ed6c0a51b` stores the canonical JSON, separate step records, raw streams, review evidence and HTML report under `%LOCALAPPDATA%\Preflight\Runs\B5B6F415FBBC105A06E473B1\578e0eab-e8f1-4e2a-83dd-140ed6c0a51b`.

The same three HTML integration tests passed on the restored Release binary in 29.507 seconds, with zero skipped. Transcript: `%TEMP%\Preflight-DocFX-d35238d-page-direction-positive.log`, SHA-256 `E598E8B0BD19BE27B4B553BDBF3513354DC1FC458352A5297728EABF16DCA346`. The complete strict Windows suite passed 1,457 tests in 4m 56.376s, with 13 upstream skips.

The real release CLI reproduced two of the independent findings. A conceptual template hook that changed Persian to English produced `<html lang="en" dir="rtl">` with `docfx.rtl.min.css`. Persian with the numbering-system extension `fa-u-nu-latn` produced no direction and selected `docfx.min.css`. Plain Persian in the same executable correctly produced `dir="rtl"` and the mirrored stylesheet. All three generated sites, configurations and logs are in `%TEMP%\Preflight-MV04-DirectionReview-a3c8399810f14859bd6ba8b0817976ca`.

## Full outcome

All 24 selected steps completed on the unchanged tree. All 20 deterministic stages passed. The four reviewers found 2 architecture, 4 correctness, 4 simplification and 7 test-quality issues. Their stderr transcripts recorded 50, 44, 70 and 81 successful commands. Examples include the two reproduced output errors above, watch-mode CSS dependencies, pagination labels and distribution tests for translated layouts. Preflight returned Findings and exit 1 after 31m 28s. The canonical record contains 17 findings and no state warning. Chrome opened the file with networking disabled and rendered 24 checks, one stylesheet and 79 links. This regression and its release restoration supply negative review evidence. The run does not count as a clean mixed pipeline.
