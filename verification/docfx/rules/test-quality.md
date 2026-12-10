# DocFX test-quality review

**DFX-TEST-01**. Identify a changed behavior that can regress while the relevant tests still pass. Trace the existing setup, action and assertion before proposing the smallest assertion or fixture that detects the regression.

Use `templates/package.json` and `templates/modern/src/*.test.ts` for template unit coverage. Use `test/docfx.Tests/BrowserTestServer.cs` and the relevant browser test for rendered-site behavior. For reload or cache reuse, check that the fixture exercises the required server response, storage state and worker lifecycle before it asserts the visible result. For distribution behavior, check the installed tool scenarios in `test/VerifyToolPackage.ps1`.

Name the affected test or nearest suite, the false-positive path and the observable result the assertion should check. Treat a deliberately different state as a separate case.
