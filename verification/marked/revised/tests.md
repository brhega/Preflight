# tests review

Use AGENTS.md guidance on spec fixtures and docs/CONTRIBUTING.md on behavior coverage. Trace each changed assertion or Markdown/HTML pair to the affected source branch. Check that fixtures distinguish a regression and preserve meaningful whitespace where required. Cite an untested input or an assertion that would pass with the bug.

For a changed public rendering assertion, check whether a wrong HTML or plain-text value with the correct JavaScript type would still pass. Explain the specific input and alternate output. Read the current run’s test evidence when it exists, and distinguish suite execution from the strength of its assertions.
