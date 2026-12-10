# MV-04 · Rendered resource URLs

This interactive run uses the entire public DocFX change that fixed resource URLs in generated pages. The .NET builder previously lost cache-busting query strings, media fragments and theme fragments when rewriting a local resource's `src`. The change also includes an integration test that builds a real article and compares its rendered image, video and hyperlink markup. [Public commit and regression test](https://github.com/dotnet/docfx/commit/70cdc59c696a1667b339dc6701f5881bcf2468f5)

## Source and selection

The clean ordinary checkout `../Preflight-MV-DocFX-Distribution` used the original upstream commit `70cdc59c696a1667b339dc6701f5881bcf2468f5`, with its actual parent `c64d62adf84e80d8cf58ea9174b2d02ec617d7df` as the base. The complete diff covers both `src/Docfx.Build/MarkupResultUtility.cs` and `test/Docfx.Build.Tests/DocumentBuilderTest.cs`. Its earlier PDF verification revision remains available at local ref `preflight-pdf-verification-2fb9e69`.

Installed Preflight 1.0.5 used the unchanged [24-step definition](docfx/docfx-windows.json) and [four independent rules](docfx/rules/). The default plan recommended 22 steps. In the actual interactive terminal, the operator also selected template lint and template tests, then confirmed `Run 24 of 24 checks?`. The full template build, lint, typecheck, tests, backend build, complete .NET suite, browser and distribution tests, both sites and all four reviewers were included.

```powershell
../Preflight/verification/docfx/run-windows.cmd --base c64d62adf84e80d8cf58ea9174b2d02ec617d7df
```

Run `321e2d55-09da-4e2e-9aef-e594912d9c1a` uses canonical folder `%LOCALAPPDATA%\Preflight\Runs\8B6A245C799006F9C2BB5E96\321e2d55-09da-4e2e-9aef-e594912d9c1a`.

## Independent reproduction

Two actual DocFX executables built the same temporary modern-template site, including a real upstream PNG. A pre-fix executable from `0c0b38a` used source blob `754c58e`, identical to the changed component in the comparison parent. A released executable from the public v2.82.0 tree used blob `53304e2`, identical to the corrected component. Both builds exited 0.

| Document input | Before, rendered URL | After, rendered URL |
| --- | --- | --- |
| Image with theme fragment | `guide.png` | `guide.png#gh-dark-mode-only` |
| Image with version query | `guide.png` | `guide.png?v=2` |
| Image with both components | `guide.png` | `guide.png?v=2#gh-dark-mode-only` |
| Hyperlink with fragment | `guide.png#page=5` | `guide.png#page=5` |

Both generated HTML files, the original Markdown, resource, configurations and build logs are under `%TEMP%\Preflight-MV04-ResourceUrls-0ce6e9b46f8e4db98d1bd4120a53d660`.

The original `TestBuildKeepsQueryAndFragmentOfSrc` passed against the exact upstream `70cdc59` Release binary in 1.804 seconds. Its canonical run's complete strict Windows suite passed 1,456 tests with 13 upstream skips and zero failures in 4m 40.798s.

The first full run completed all 24 selected stages with 22 passes and three reviewer findings, exit 1. Architecture passed with 37 successful commands and simplification passed with 20. Correctness used 25 commands and found that repeated URL parameters could collapse in a custom link resolver. Test quality used 23 commands and found that the original fixture neither moved the resource nor tested a query without a fragment. The local report opened in offline Chrome with 24 panels, one stylesheet and 79 links.

The added real build test used a custom CDN link generator and a Markdown image with two `layer` values. Its first rendered URL contained `&amp%3blayer=blue`, exposing an HTML entity treated as part of the second key. After correctly decoding the attribute at the URI boundary, it rendered `layer=red%2cblue`, confirming the independent reviewer's second failure. The updated asset test also moves the resource into `assets` and verifies a query-only image.

A second real asset named `layers&colors.svg` exposed double encoding, then a missing destination mapping during the initial source lookup. The corrected builder decodes the HTML attribute before looking up the file or merging a custom URI and encodes the value when writing HTML. The URI merger keeps the source values separate and preserves the position of an overridden key. The raw model still has a URL query separator, while the serialized HTML contains `&amp;`. A copied SVG, its public CDN path, the raw repeated query and the fragment are asserted separately.

Two bounded negative controls proved the upstream test changes detect regressions. Bypassing rewriting for suffixed image URLs failed on the absent `assets/` directory. Dropping only query-only suffixes failed on the missing `?v=2`. Both real test runs returned 2, and the original implementation bytes were restored after the controls. The logs are `%TEMP%\Preflight-resource-url-relocation-negative.log` and `%TEMP%\Preflight-resource-url-query-only-negative.log`.

Clean local revision `bba536ef506e5a27fe5bc7d70dba40eaab55a945` passed 12/12 document builder cases in 3.296s and 23/23 URI cases in 1.699s, then passed upstream formatting. Applying the retained [resource URL correction](docfx-resource-url.patch) to public commit `70cdc59` in a separate Git index reproduced tree `17673958e2525e0fa71ecbff64fa94ffb5eb19e3`. Patch SHA-256: `984D54AF2C6143C889EED56A70895D69D8F7F55E45C9B1BA762915782A413C8F`.

Corrected run `c61935eb-48c0-49f4-8fa9-107fa1983a30` uses the same original parent, all five changed files, unchanged pipeline and original four rules. The installed interactive command again displayed both extra frontend checks as selected and confirmed `Run 24 of 24 checks?`.

The corrected run's full .NET stage found the same upstream `ValidateBookmarkTest.TestBasicFeature` failure as the separate PDF run. It expected five log entries and received six. An instrumented copy preserved every assertion. Twenty whole-assembly runs passed, and a direct full solution run passed 1,457 with 13 project skips. The original transcripts do not identify the sixth entry.

A controlled overlap of the two real xUnit methods `TestBasicFeature` and `TextDirectionTest.RemoveInvalidDir_ReportsAnInvalidDirectionOnce` then reproduced exactly five bookmark diagnostics plus an unrelated `InvalidTextDirection` diagnostic. The bookmark test failed with exit 2. Putting the direction test in the existing `docfx STA` collection alongside the bookmark test retained both original assertions and gave five bookmark diagnostics, two passes and exit 0 under the same timing control. All temporary diagnostic source edits were restored. Transcripts are in `%TEMP%\Preflight-bookmark-overlap-1b612b41c18f47299796bfb6d10b2334`.

The full reviewers found a separate URL contract between the HTML writer and bookmark validator. A real `docfx build --warningsAsErrors` reported missing bookmarks for both valid anchors `r&d` and `a&b` and exited -1. Another build treated the apostrophe in `O'Reilly` as a fragment delimiter. Offline Chrome also confirmed that a valid `#part&colon;one` link reached no element. The source Markdown, original HTML and transcripts are under `%TEMP%\Preflight-URL-Bookmark-19ccb05c0084477da2106b33642fa300`.

Run `c61935eb-48c0-49f4-8fa9-107fa1983a30` completed all 24 checks, with 20 passes. Its .NET suite recorded 1,460 passes, one failure and 13 upstream skips. The four reviewers completed 25, 38, 61 and 46 successful commands and returned five findings. The source stayed clean. Offline Chrome displayed Failed, 24 checks, one stylesheet and 79 links.

After the shared HTML reader and bookmark checks were corrected, the earlier two real CLI builds passed with warnings treated as errors, zero warnings and zero errors. Offline Chrome resolved `#part:one` to its existing element and retained `target.html?name=O'Reilly`. The three affected builder/validator test classes passed their 51 cases in 3.411s; the URI class passed its 24 cases in 1.579s.

The raw-attribute and comma-value controls each failed their new specific assertion with exit 2, then the original bytes were restored. Their transcripts are `%TEMP%\Preflight-resource-url-raw-attribute-negative.log` and `%TEMP%\Preflight-resource-url-comma-value-negative.log`. The restored tree passed all 75 focused tests and upstream formatting.

Commit `4504ea5165a613bd1f775fae0db8adb4586bfbd5` is reproducible by applying the first patch and the [bookmark and entity corrections](docfx-resource-bookmarks.patch) to public commit `70cdc59`. The incremental patch SHA-256 is `751C45C0ED8D8548C436DB0B381983387E96FA0EBE455B414298B81D43E1F29D`. A separate Git index produced the exact complete tree `7e0e38a59400dee84e998de3655c16c648d35b49`. Installed 1.0.5 confirmed all 24 checks for run `6d50778d-91e9-4e6c-b044-e376a435a51f` against the original parent and unchanged definition.

The final URL run completed all 24 checks in 26m 19s. All 20 deterministic checks passed, including 1,463 passing .NET tests with 13 upstream skips. The four reviewers completed 31, 45, 29 and 25 successful commands. They reported one architecture, one correctness and two test-quality findings. Preflight returned Findings and exit 1, with no state warning. An offline Chrome session displayed the 24 checks, one stylesheet and 79 links.

Two real builds confirmed the production findings. An xref to the UID for `guide&amp;.md` emitted `guide%26.md` although the generated page was `guide&amp;.html`. For a fragment containing a zero-padded numeric character reference, offline Chrome read the heading ID as `r©`, the hyperlink as `#r&#00000169;`, and found no target. The source and output are under `%TEMP%\Preflight-xref-path-2dd3f3f3306a452799066fdc2816210f`. The other findings identify missing coverage for IDs starting with a hash and double quotes in rewritten query strings. This run supplies negative review evidence. [The separate public metadata change](MV-04-derived-classes.md) uses the same full external definition.
