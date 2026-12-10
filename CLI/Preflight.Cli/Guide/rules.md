# Configure independent reviews

Give each reviewer one question drawn from a named project standard. A correctness reviewer can inspect the changed behavior and callers. A test reviewer can compare assertions with the behavior they claim to cover. Require the rule, source location, rationale and a suggested correction for each finding.

Launch a fresh read-only agent process for each review. Refer to `{rules}` and `{mergeBase}` from a plain-text prompt. Ask the reviewer to inspect the actual diff and surrounding files. Have it return an empty findings array when it completes the review and finds no issue. If your schema includes a Boolean `reviewCompleted` field, ask the reviewer to set it to false when it cannot inspect the required evidence. Preflight records an incomplete review as a failure.

Use this step with the schema below and a local `correctness.md` rules file.

```json
{
  "id": "correctness",
  "name": "Correctness review",
  "type": "agentic",
  "executable": "codex",
  "arguments": [
    "exec", "--sandbox", "read-only", "--ephemeral",
    "--output-schema", "{schema}", "-o", "{result}",
    "Read the rules in {rules}. Review the changes against {mergeBase}. Inspect the affected code and tests."
  ],
  "rules": "correctness.md",
  "schema": "review.schema.json",
  "resultFile": "correctness.json",
  "format": "findings"
}
```

On Windows, if npm installed Codex as `codex.cmd`, set `executable` to `cmd` and put `"/d", "/c", "codex"` before `"exec"` in the arguments.

The following output schema works with Codex structured output and Preflight's findings format. Save it next to the external definition as review.schema.json.

```json
{
  "type": "object",
  "properties": {
    "findings": {
      "type": "array",
      "items": {
        "type": "object",
        "properties": {
          "description": {
            "type": "string"
          },
          "severity": {
            "type": [
              "string",
              "null"
            ]
          },
          "file": {
            "type": [
              "string",
              "null"
            ]
          },
          "ruleId": {
            "type": [
              "string",
              "null"
            ]
          },
          "ruleReference": {
            "type": [
              "string",
              "null"
            ]
          },
          "rationale": {
            "type": [
              "string",
              "null"
            ]
          },
          "recommendation": {
            "type": [
              "string",
              "null"
            ]
          },
          "line": {
            "type": [
              "integer",
              "null"
            ]
          }
        },
        "required": [
          "description",
          "severity",
          "file",
          "ruleId",
          "ruleReference",
          "rationale",
          "recommendation",
          "line"
        ],
        "additionalProperties": false
      }
    }
  },
  "required": [
    "findings"
  ],
  "additionalProperties": false
}
```
