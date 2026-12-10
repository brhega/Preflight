# DocFX architecture review

**DFX-ARCH-01**. Trace each changed responsibility to the component that owns it. Report a boundary violation only when a specific caller, plugin, generated asset or package would need to duplicate logic or could no longer consume its contract.

Use the nearest project reference or interface as evidence. The CLI delegates document building to the app and build projects. Document processors implement `src/Docfx.Plugins/IDocumentProcessor.cs`. The modern template builds the UI and search worker as separate entry points in `templates/build.js`. Check both ends of a changed worker message or generated asset path. The CLI package shares templates across frameworks and locates them differently for normal publish output, as defined in `src/docfx/docfx.csproj`.

Cite the owning contract in `ruleReference` and name the affected consumer in the rationale.
