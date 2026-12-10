# Preflight.Core.Access.Pipeline.Service

PipelineAccess reads versioned JSON and fingerprints the definition and referenced files. File and syntax errors identify the input.

Project references include `Preflight.Core.Access.Pipeline.Interface`.

The caller selects a JSON file. ReadAsync rejects malformed JSON, duplicate properties, unknown fields and invalid enum names. It resolves rules and schemas relative to that file and hashes their contents with the definition. Engine validation reports missing resources, including those on unselected steps.

Exercise the implementation through the invalid-definition cases in MV-14 and the changed-rule case in MV-22.

Run `dotnet test Preflight.slnx` from the repository root. See [the verification ledger](../../verification/Acceptance.md) for installed-tool evidence.
