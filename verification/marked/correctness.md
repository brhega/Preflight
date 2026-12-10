# correctness review

Apply Marked’s CommonMark and GFM compatibility priorities from docs/CONTRIBUTING.md. Trace changed syntax from Tokenizer and Lexer into the generated token and Parser output. Compare with the relevant upstream spec and existing fixtures. Report observable behavior changes that break supported input or extension hooks.
