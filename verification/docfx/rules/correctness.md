# DocFX correctness review

**DFX-COR-01**. Trace changed behavior from a documented DocFX input to generated content, a CLI result or an action in the rendered site. Report a regression when a supported input produces an incorrect observable result.

Check the applicable contract in `docs/docs/config.md`, `docs/docs/template.md` or `docs/reference/docfx-cli-reference/`. For modern search, follow index generation, worker initialization, cache reuse and query rendering through `templates/modern/src/search-worker.ts` and `templates/modern/src/search.ts`. Distinguish first visits from repeat visits, and test the reasoning against the active language and search settings.

Identify a minimal input and the expected and actual behavior. Cite the project contract or caller that establishes the expectation.
