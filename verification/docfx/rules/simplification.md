# DocFX simplification review

**DFX-SIM-01**. Report new branches, conversions or duplicate implementations only when an existing project operation can replace them with the same observable behavior.

Compare the changed flow with the nearest callers. In modern search, inspect the division of work among `search-index.ts`, `search-words.ts` and `search-worker.ts` under `templates/modern/src/`. In C#, check adjacent DocFX helpers and the simplification rules in `.editorconfig`. Preserve cache versions, language handling, emitted formats, diagnostics and cross-framework behavior when relevant.

Name the exact removable operation and its replacement. Explain why the replacement handles each distinct input in the changed code.
