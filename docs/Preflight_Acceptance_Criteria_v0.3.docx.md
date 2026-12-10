**IMPLEMENTATION READINESS  /  CHECKLIST**

# **Preflight**

# **Acceptance Criteria**

Checklist v0.3  \|  December 9, 2026  \|  Design baseline v0.3

## **Purpose**

A comprehensive, observable implementation checklist for Preflight: a local, reusable verification engine that executes external pipeline definitions to improve code quality before peer review. Check an item after demonstrating the capability, preferably with repeatable test evidence.

## **Scope and interpretation**

V1 product capabilities (149 criteria): Sections 01–08, 10–11, 17–19. Project-defined verification examples (32): Sections 12–14. Future candidates (12): Section 15\. Red-green is a configurable use case; mutation testing and V2 enhancements are deferred.

## **Responsibility boundary**

Preflight runs against an existing local repository/worktree, evaluates configured checks, shows live progress and produces structured results. The developer or their external agent fetches PR metadata and branches, creates worktrees, authors pipeline configuration, applies fixes and handles PR publication. Preflight does not check work-item acceptance criteria, manage PRs or modify source through automated review in V1.

Human review remains an engineering-process objective outside Preflight. No approval prompt, approval state or publication gate is required in V1.

## **Approved architecture**

Standalone .NET 10 tool; private local folder feed; modular Core with Manager/Engine/Access Interface and Service pairs; CLI and Tests solution folders; Spectre.Console; independent Core; sequential V1; external configuration; reporting-only reviews; fixed per-user evidence storage and automatic HTML report.

## **Using the checklist**

Every criterion starts with “User is able to…” and includes an example. IDs are retained; retired IDs are not reused. Syntax and schema examples are illustrative; fixed storage and report-first behavior are requirements. Verify with observed real-world evidence, not toy demonstrations.

Checklist total: 193 active criteria. The completion gate in Implementation Guidance v0.5 is mandatory.

**01  /  V1 • PRODUCT CAPABILITIES**

# **Installation & invocation**

The installed tool runs against a prepared local worktree. Full verification is the default; other modes are optional entry points.

| Check / ID | Acceptance criterion | Concise example |
| ----- | :---- | :---- |
| ☐AC-01.01 | User is able to install Preflight as a standalone .NET tool from a private local folder feed without signing in. | dotnet tool install \--global Preflight.Cli \--source C:\\NuGet\\Preflight |
| ☐AC-01.02 | User is able to run Preflight against an existing local repository or agent-prepared worktree without cloning the Preflight source. | From C:\\Worktrees\\PR-12345: preflight run \--config Sales.yaml |
| ☐AC-01.03 | User is able to identify the installed version and get help for supported commands. | preflight \--version; preflight \--help |
| ☐AC-01.04 | User is able to run the full configured pipeline by default, with interactive selection when using the interactive interface. | preflight run → select checks → live run → HTML opens |
| ☐AC-01.05 | User is able to run only deterministic verification when desired. | preflight deterministic → builds and tests, no AI reviews |
| ☐AC-01.06 | User is able to run only agentic verification when desired. | preflight agentic → selected AI review steps |
| ☐AC-01.07 | User is able to preview the applicable steps without executing verification commands. | preflight plan → proposed checks and skip reasons |
| ☐AC-01.08 | User is able to invoke the full pipeline from an external agent without any interactive prompts. | preflight run \--non-interactive \--config Sales.yaml |
| ☐AC-01.09 | User is able to receive machine-readable JSON results automatically on every run, including noninteractive runs. | Run ends → result.json; no \--json flag. |
| ☐AC-01.10 | User is able to use Preflight independently of all PR management operations. | Agent prepares PR worktree externally; Preflight runs local checks only. |
| ☐AC-01.11 | User is able to select a pipeline for a different application using the same installed tool. | Same executable; Sales.yaml or Inventory.yaml. |

Completion: \_\_\_\_\_\_ / 11  \|  Record evidence against the AC IDs.

## **Examples**

The same installed executable uses different external pipeline definitions. See the next page for complete workflows, including draft PR preparation by the external agent.  
preflight run \--config C:\\Preflight\\Pipelines\\Sales.yaml  
preflight run \--config C:\\Preflight\\Pipelines\\Inventory.yaml

**01  /  V1 • PRODUCT CAPABILITIES**

# **Examples — complete invocation workflows**

Illustrative command contract; exact option names remain open. All commands run on the developer’s machine.

## **A. Two applications, one installed executable**

dotnet tool install \--global Preflight.Cli \--source C:\\NuGet\\Preflight  
Set-Location C:\\Worktrees\\Sales  
preflight run \--config C:\\Preflight\\Pipelines\\Sales.yaml  
Set-Location C:\\Worktrees\\Inventory  
preflight run \--config C:\\Preflight\\Pipelines\\Inventory.yaml

Both calls use the same engine. The external configuration defines different commands, rules and paths. Interactive runs present the proposed checks before execution.

## **B. Developer asks their own agent to run draft PR 12345**

Prompt: “Run Preflight for the current draft PR 12345 in Sales.” The agent resolves the PR and its source/target refs using its existing Azure DevOps tools. It fetches the required refs and prepares a local worktree; this is external to Preflight. The following example assumes the resolved source is feature/order and the target is main.  
\#\# External agent: from the local Sales repository  
az repos pr show \--id 12345 \--output json  
git fetch origin  
git worktree add \--detach C:\\Worktrees\\PR-12345 origin/feature/order  
Set-Location C:\\Worktrees\\PR-12345

\#\# Preflight: existing local worktree and comparison ref  
preflight run \--config C:\\Preflight\\Pipelines\\Sales.yaml \`  
  \--base origin/main \--non-interactive

The external agent verifies refs and worktree, invokes Preflight, then consumes the absolute result.json path printed by the tool. No browser launches noninteractively. No PR retrieval, worktree creation, code fix or publication belongs to Preflight.

## **C. Other entry points**

preflight plan \--config Sales.yaml \--base origin/main  
preflight deterministic \--config Sales.yaml \--base origin/main  
preflight agentic \--config Sales.yaml \--base origin/main  
preflight \--help  
preflight \--version

The plan does not run commands. Filtered runs execute the selected verification type and any necessary configured preparation according to the chosen policy. All actual runs emit JSON results; no \--json flag is required.

**02  /  V1 • PRODUCT CAPABILITIES**

# **External pipeline configuration**

All project-specific definitions remain external. Validate the complete definition before executing any step.

| Check / ID | Acceptance criterion | Concise example |
| ----- | :---- | :---- |
| ☐AC-02.01 | User is able to choose an external pipeline definition to run. | preflight run \--config C:\\Engineering\\api.yaml |
| ☐AC-02.02 | User is able to use different pipeline definitions with the same installed application. | api.yaml runs dotnet; web.yaml runs npm. |
| ☐AC-02.03 | User is able to change a pipeline step without rebuilding or reinstalling Preflight. | Edit the build command, then run again. |
| ☐AC-02.04 | User is able to identify and describe individual checks in the pipeline definition. | id: backend-build; name: Backend build |
| ☐AC-02.05 | User is able to classify executable checks as deterministic or agentic. | type: deterministic / agentic |
| ☐AC-02.06 | User is able to configure the executable command and its arguments for a step. | command: npm run build:Debug |
| ☐AC-02.07 | User is able to set the working directory for each command relative to the target project or an explicitly supplied location. | workingDirectory: frontend/ |
| ☐AC-02.08 | User is able to define the execution order, including preparation commands before verification. | steps: install, build, test, review |
| ☐AC-02.09 | User is able to specify repository-relative file and directory patterns for recommending steps. | appliesWhen.paths: \[backend/\*\*\] |
| ☐AC-02.10 | User is able to specify focused rules and relevant inputs for a particular review. | rules: rules/manager.md |
| ☐AC-02.11 | User is able to specify a step’s tool-produced result format and run-scoped output path when applicable. | result.path: \<run-directory\>/evidence/manager.json; format: json |
| ☐AC-02.12 | User is able to receive actionable validation errors before any step starts when the definition has detectable problems. | Duplicate step ID or missing rule file → validation fails; no steps run. |
| ☐AC-02.13 | User is able to configure project preparation steps that execute first when selected. | npm ci; dotnet restore; then build/test/review. |
| ☐AC-02.14 | User is able to configure whether execution stops or continues when a step fails. | onFailure: stop for build; continue for optional checks. |
| ☐AC-02.15 | User is able to discover the invalid step, field or path when the entire configuration is checked. | steps\[3\].rules: file not found → blocked before execution. |

Completion: \_\_\_\_\_\_ / 15  \|  Record evidence against the AC IDs.

## **Examples**

See the following page for a complete illustrative configuration and its pre-execution validation behavior.

**02  /  V1 • PRODUCT CAPABILITIES**

# **Examples — pipeline definition & validation**

This is conceptual YAML, not a finalized contract. Other formats or equivalent field names are acceptable.

steps:  
  \- id: frontend-setup  
    type: deterministic  
    command: npm ci  
    workingDirectory: frontend  
    appliesWhen.paths: \[frontend/\*\*, shared/\*\*\]  
    onFailure: stop  
  \- id: frontend-build  
    type: deterministic  
    command: npm run build:Debug  
    workingDirectory: frontend  
    appliesWhen.paths: \[frontend/\*\*, shared/\*\*\]  
    onFailure: stop  
  \- id: backend-test  
    type: deterministic  
    command: dotnet test  
    workingDirectory: backend  
    onFailure: stop  
  \- id: manager-review  
    type: agentic  
    command: codex exec ...  
    rules: C:/Preflight/Rules/manager.md  
    appliesWhen.paths: \[backend/Managers/\*\*\]  
    result.path: manager-review-raw.json  
    result.format: json  
    onFailure: continue

Preparation steps are ordinary configured steps placed first. npm ci is appropriate with a committed lockfile; choose npm install, dotnet restore or another command as needed. Setup should be selected whenever a check that needs it is selected. Required preparation and filtered-run selection policy remain to be specified.

## **Validate before starting**

Configuration invalid: steps\[3\].rules  
Rule file not found: C:/Preflight/Rules/manager.md  
No pipeline commands executed.

Validate detectable configuration problems across the complete definition, including missing references, invalid fields, duplicate IDs, invalid directories and obvious unavailable prerequisites when knowable. Do not guarantee advance detection of runtime failures such as registry authentication, agent quota or dynamically created files.

## **Failure policy**

A failed build configured to stop prevents later checks and marks them Not run. A failed step configured to continue permits eligible later steps but remains a failure in the final result. How agent findings affect failure policy is an open decision; findings and execution failures must stay distinct.

**03  /  V1 • PRODUCT CAPABILITIES**

# **Change detection & step selection**

Preflight inspects local Git state only. The caller selects the existing worktree and supplies the comparison context; no remote PR handling.

| Check / ID | Acceptance criterion | Concise example |
| ----- | :---- | :---- |
| ☐AC-03.01 | User is able to run against a locally available worktree and specify the local comparison reference used to recommend checks. | In PR worktree: preflight plan \--config Sales.yaml \--base origin/main |
| ☐AC-03.02 | User is able to see the local worktree, comparison reference and changed files or scope being evaluated. | Worktree: PR-12345; base: origin/main; changed: API, Manager. |
| ☐AC-03.03 | User is able to receive a recommended set of checks based on the configured applicability rules and the detected diff. | API file changed → API review and backend checks selected. |
| ☐AC-03.04 | User is able to customize the file and directory patterns that preselect each check. | frontend/\*\* selects frontend checks; API-only diff does not. |
| ☐AC-03.05 | User is able to include cross-cutting or shared changes in the recommendation when configured. | Shared API contract changed → frontend checks also selected. |
| ☐AC-03.06 | User is able to review recommended and non-recommended steps before execution. | \[x\] Backend tests; \[ \] Frontend tests |
| ☐AC-03.07 | User is able to see why a check is recommended or not applicable. | Frontend tests: no matching changed files. |
| ☐AC-03.08 | User is able to select an additional applicable or non-recommended check before execution, subject to project policy. | Enable Frontend tests manually. |
| ☐AC-03.09 | User is able to deselect a suggested check where project policy permits. | Uncheck Security review; recorded as user-skipped. |
| ☐AC-03.10 | User is able to see the final selected count and confirm the execution plan before commands start. | 7 of 10 selected → Confirm. |
| ☐AC-03.11 | User is able to cancel or exit the selection screen without running the pipeline. | Cancel → no commands started. |
| ☐AC-03.12 | User is able to see an explicit outcome when no checks are selected, change scope is unknown or selection is invalid. | Base ref missing → explain; never claim verified. |
| ☐AC-03.13 | User is able to use the same local diff-based recommendations in a noninteractive invocation. | \--non-interactive → execute recommended steps, record skipped checks. |

Completion: \_\_\_\_\_\_ / 13  \|  Record evidence against the AC IDs.

## **Examples**

The agent has already fetched origin/main. A local comparison identifies changed paths; project-defined patterns drive recommendations. The exact comparison policy for merge bases, local edits and missing refs is open.  
preflight plan \--config Sales.yaml \--base origin/main  
Changed: backend/Managers/OrderManager.cs  
\[x\] Manager review — matched backend/Managers/\*\*  
\[ \] Frontend build — no matching paths

**04  /  V1 • PRODUCT CAPABILITIES**

# **Pipeline execution & reliability**

One step at a time in V1. The default run includes both verification types. Setup is ordinary configured execution.

| Check / ID | Acceptance criterion | Concise example |
| ----- | :---- | :---- |
| ☐AC-04.01 | User is able to execute both configured deterministic and agentic steps in the default full pipeline run. | preflight run → setup → build → tests → reviews |
| ☐AC-04.02 | User is able to have steps run in the configured sequence, one pipeline step at a time in V1. | Backend tests start after Backend build completes. |
| ☐AC-04.03 | User is able to run the chosen steps automatically without an AI manager deciding the order or marking them complete. | Core advances from build to tests after observing completion. |
| ☐AC-04.04 | User is able to execute commands in the configured target-project context. | npm run build:Debug executes in frontend/. |
| ☐AC-04.05 | User is able to see selected steps execute once and unselected steps remain unexecuted. | Accessor review: Skipped; no reviewer launched. |
| ☐AC-04.06 | User is able to receive the actual command completion outcome rather than a presumed success. | dotnet build returns exit code 1 → Failed. |
| ☐AC-04.07 | User is able to know when a required tool cannot be started. | Agent executable not found: codex. |
| ☐AC-04.08 | User is able to see whether execution stopped or continued according to the failed step’s configured policy. | Build failed (stop) → all later checks Not run. |
| ☐AC-04.09 | User is able to see a clear outcome if a command fails to complete within its applicable execution limit. | Manager review: Timed out; not passed. |
| ☐AC-04.10 | User is able to stop an in-progress verification run without leaving the run marked as successful. | Ctrl+C → current run Cancelled; remaining steps not run. |
| ☐AC-04.11 | User is able to run another pipeline after a failure or cancellation. | Rerun after fixing a build error → new run starts. |
| ☐AC-04.12 | User is able to use Preflight without requiring a graphical UI, hosted workflow service or custom AI harness. | Local CLI invokes installed dotnet, npm and agent CLIs. |
| ☐AC-04.13 | User is able to run configured preparation commands before dependent verification on a fresh worktree. | npm ci → npm run build:Debug → npm run test. |
| ☐AC-04.14 | User is able to continue independent later checks when the failed step permits continuation, without concealing the failure. | Lint failed (continue) → review runs; final result records lint failure. |
| ☐AC-04.15 | User is able to receive useful diagnostic output when a runtime-only problem cannot be found during initial validation. | npm ci failed: registry authentication; log and failed step retained. |

Completion: \_\_\_\_\_\_ / 15  \|  Record evidence against the AC IDs.

## **Examples**

A new worktree has no node\_modules. Its first selected steps install dependencies, then build. Build failure stops the run when configured.  
Setup: Passed  \| Build: Failed (exit 1\)  
Tests: Not run — stopped after build failure  
Final result: failed; step results and logs available.

**05  /  V1 • PRODUCT CAPABILITIES**

# **Deterministic verification**

Existing project tools supply objective evidence. Do not hardcode language- or framework-specific validation.

| Check / ID | Acceptance criterion | Concise example |
| ----- | :---- | :---- |
| ☐AC-05.01 | User is able to configure a deterministic check using an existing project command. | type: deterministic; command: dotnet test |
| ☐AC-05.02 | User is able to run frontend and backend build checks independently when selected. | npm run build:Debug; dotnet build |
| ☐AC-05.03 | User is able to run frontend and backend test suites independently when selected. | npm run test; dotnet test |
| ☐AC-05.04 | User is able to run existing integration, browser, lint, type-check and analysis commands as separate checks. | npm run lint; npx tsc \--noEmit |
| ☐AC-05.05 | User is able to use deterministic evidence, such as the process exit status or configured test report, to determine the check outcome. | Exit 0 and valid test results → Passed. |
| ☐AC-05.06 | User is able to see failed deterministic checks reported as failures rather than AI opinions. | 2 failed tests → Backend tests: Failed. |
| ☐AC-05.07 | User is able to inspect useful test or analysis results when the configured tool produces them. | 842 passed, 2 failed; link/path to test-results.xml. |
| ☐AC-05.08 | User is able to configure a new objective rule check without adding application-specific behavior to Core. | Add architecture-tests → dotnet test \<project\>. |
| ☐AC-05.09 | User is able to use a deterministic mechanism for a mechanically enforceable team rule when available. | ESLint or architecture test reports a rule violation. |

Completion: \_\_\_\_\_\_ / 9  \|  Record evidence against the AC IDs.

## **Examples**

Use any existing commands as configured steps. A regression-proof script can be another deterministic check; Preflight need not implement the test-manipulation behavior.  
command: npm run test  
command: dotnet test  
command: pwsh \-File verify-regression.ps1

Optional red-green example: the project-owned script proves the same regression test fails for the intended behavioral reason against unfixed code and passes against fixed code. It emits evidence and an outcome. An agentic check can instead review test quality or evidence using focused guidance. Preflight does not need built-in regression detection, Git rollback, test orchestration or worktree isolation.

**06  /  V1 • PRODUCT CAPABILITIES**

# **Specialized agentic verification**

Independent, focused coding standards and quality reviews. Reporting-only is the V1 default; no automatic remediation or work-item requirements sign-off.

| Check / ID | Acceptance criterion | Concise example |
| ----- | :---- | :---- |
| ☐AC-06.01 | User is able to configure an agentic step that invokes an existing coding-agent CLI. | type: agentic; command: codex exec ... |
| ☐AC-06.02 | User is able to configure multiple narrowly focused reviews instead of a single all-purpose prompt. | api-review, simplification-review, test-quality-review |
| ☐AC-06.03 | User is able to run each selected reviewer independently of the implementing agent’s conversation. | Fresh review receives diff and rules, not the implementation chat. |
| ☐AC-06.04 | User is able to supply the relevant code changes and surrounding project context to a review. | Review the current diff and relevant source files. |
| ☐AC-06.06 | User is able to supply relevant existing verification evidence when needed. | Test quality reviewer reads configured test results. |
| ☐AC-06.07 | User is able to assign a different, focused rule file or instructions to each review. | manager-review → manager.md; api-review → api.md |
| ☐AC-06.08 | User is able to add or change a team rule outside the installed application and have the next review use it. | Edit accessor.md → rerun accessor review. |
| ☐AC-06.09 | User is able to configure the agent to return structured findings matching the expected result definition. | codex exec \--output-schema review.json \-o result.json |
| ☐AC-06.10 | User is able to run agentic verification as reporting-only by default, without reviewers applying code fixes. | Read-only reviewer reports findings; no source edits or remediation action in V1. |
| ☐AC-06.11 | User is able to see a completed review with no reported findings distinguished from a completed review with findings. | API review: No findings; Manager review: 2 findings. |
| ☐AC-06.12 | User is able to recognize an unavailable, interrupted or unsuccessful agent invocation as an execution problem. | Agent authentication failed → Error, not No findings. |

Completion: \_\_\_\_\_\_ / 11  \|  Record evidence against the AC IDs.

## **Examples**

Invoke an existing coding-agent CLI in a fresh review context. The rule file specifies the review scope and structured output. For example:  
codex exec \--sandbox read-only \--output-schema review.json \`  
  \-o \<run-directory\>/evidence/manager.raw.json "Review using manager.md"

The configured reviewer reports findings without changing source. Resolve the run-directory token to the allocated fixed-root folder. The output destination must be writable; paths and provider options are illustrative.

**07  /  V1 • PRODUCT CAPABILITIES**

# **Interactive live execution view**

Spectre.Console presentation; progress reflects actual execution. The interface does not determine step outcomes.

| Check / ID | Acceptance criterion | Concise example |
| ----- | :---- | :---- |
| ☐AC-07.01 | User is able to transition from the confirmed step-selection view into a live execution display. | Confirm → Running verification table appears. |
| ☐AC-07.02 | User is able to see every configured step represented with a clear name and current status. | Backend build \| Running \| 3.2s |
| ☐AC-07.03 | User is able to distinguish waiting, running, passed, findings, failed, skipped and cancelled or not-run states. | Waiting …; Passed ✓; Findings \!; Failed × |
| ☐AC-07.04 | User is able to distinguish statuses visually by icons and colors while retaining readable status text. | Green Passed; amber Findings; red Failed; gray Skipped. |
| ☐AC-07.05 | User is able to see the overall progress bar update as selected steps finish. | \[======----\] 6/10 selected checks completed. |
| ☐AC-07.06 | User is able to see the count of completed selected steps, separately from pass or finding counts. | 4/8 completed; 3 passed; 1 with findings. |
| ☐AC-07.07 | User is able to see total elapsed time update while a run is executing. | Elapsed: 02:18 |
| ☐AC-07.08 | User is able to see individual step durations, including the current running step and completed steps. | Manager review \| Running \| 27.0s |
| ☐AC-07.09 | User is able to see skipped steps with their reason, without counting them as executed or passed. | Frontend build \| Skipped \| Not applicable |
| ☐AC-07.10 | User is able to see current execution activity or available command output before the whole pipeline finishes. | \[Backend tests\] Running 842 tests... |
| ☐AC-07.11 | User is able to access useful detailed output for an individual step without losing the final result. | Backend build → output/log reference. |
| ☐AC-07.12 | User is able to see findings or errors reflected in the display as their result becomes available. | Manager review \| Findings: 2 \| 42.6s |

Completion: \_\_\_\_\_\_ / 12  \|  Record evidence against the AC IDs.

## **Examples**

After selection confirmation, the CLI switches to a live table. Selected steps count toward progress; skipped steps do not count as passes.  
Progress \[====------\] 2/5 completed   Elapsed 00:43  
✓ Setup        Passed       12s  
✓ Build        Passed       18s  
… Tests        Running      13s  
– Web review   Skipped      no matching paths  
  API review   Waiting  
  Simplify     Waiting

**08  /  V1 • PRODUCT CAPABILITIES**

# **Structured findings & run results**

Automatic per-step and consolidated JSON; Core owns aggregation. All Preflight artifacts are run-scoped under the fixed per-user root. See Section 18 for report and history behavior.

| Check / ID | Acceptance criterion | Concise example |
| ----- | :---- | :---- |
| ☐AC-08.01 | User is able to receive a consolidated JSON result automatically for a run that completes, fails or is cancelled, when output can be written. | result.json → statuses, counts, evidence, findings. |
| ☐AC-08.02 | User is able to see which check produced each finding. | stepId: manager-review |
| ☐AC-08.03 | User is able to see a concise description of the reported problem. | description: Unnecessary abstraction in validation. |
| ☐AC-08.04 | User is able to see the severity or priority supplied by the configured review format. | severity: warning |
| ☐AC-08.05 | User is able to locate the affected source when a finding has a relevant file and line. | file: OrderManager.cs; line: 87 |
| ☐AC-08.06 | User is able to identify the documented rule involved when a finding cites one. | ruleId: MGR-004; ruleReference: manager.md |
| ☐AC-08.07 | User is able to see the proposed correction or rationale when the reviewer supplies it. | recommendation: Reuse the existing validation method. |
| ☐AC-08.08 | User is able to obtain findings in a predetermined, parseable format, regardless of invocation mode. | findings: \[{file, line, description, ...}\] |
| ☐AC-08.09 | User is able to configure expected result definitions appropriate to a project or review step. | Manager and test-quality reviews use configured JSON schemas. |
| ☐AC-08.10 | User is able to see invalid or missing required structured output reported explicitly. | Invalid result: missing findings array → Error. |
| ☐AC-08.11 | User is able to distinguish execution success from the verification outcome. | execution: completed; verification: findings |
| ☐AC-08.12 | User is able to retrieve recorded status, duration, output evidence and skip reason for each relevant step. | status, durationMs, logPath, skipReason |
| ☐AC-08.13 | User is able to obtain an individual JSON result for each executed step, including steps whose command only returns an exit code. | backend-build.json → exitCode: 0; status: passed. |
| ☐AC-08.14 | User is able to obtain a consolidated result generated by Preflight from the individual step results without an additional AI agent. | steps/manager-review.json \+ build.json → result.json |
| ☐AC-08.15 | User is able to locate the individual and final result files easily after execution. | Absolute path to %LOCALAPPDATA%\\Preflight\\Runs\\…\\result.json |
| ☐AC-08.16 | User is able to distinguish results from different runs without mixing stale step output into the new result. | Run B uses only Run B results, not a prior manager.json. |

Completion: \_\_\_\_\_\_ / 16  \|  Record evidence against the AC IDs.

## **Examples**

See the next page for example step and final JSON. Individual tool reports may be referenced; Preflight creates its own step result even when the tool only supplies an exit status.

**08  /  V1 • PRODUCT CAPABILITIES**

# **Examples — step results and final output**

Illustrative JSON fields. The fixed root is %LOCALAPPDATA%\\Preflight\\Runs; see Section 18\. Each run has its own directory.

\<unique-run-id\>/  
  result.json          \# canonical consolidated JSON  
  report.html          \# styled review report  
  steps/               \# individual normalized JSON  
  logs/                \# command output  
  evidence/            \# raw tool artifacts

## **A. Deterministic step result**

{  
  "stepId": "frontend-build", "execution": "completed",  
  "outcome": "passed", "exitCode": 0, "durationMs": 12400,  
  "findings": \[\]  
}

## **B. Agentic step result**

{  
  "stepId": "manager-review", "execution": "completed",  
  "outcome": "findings", "durationMs": 42000,  
  "findings": \[{  
    "ruleId": "MGR-004", "file": "OrderManager.cs", "line": 87,  
    "severity": "warning", "description": "Unnecessary wrapper",  
    "recommendation": "Reuse the existing method"  
  }\]  
}

## **C. Consolidated pipeline result**

{  
  "runId": "run-123", "execution": "completed",  
  "outcome": "findings",  
  "steps": \[  
    {"id": "frontend-build", "result": "steps/frontend-build.json"},  
    {"id": "manager-review", "result": "steps/manager-review.json"}  
  \],  
  "findingCount": 1  
}

Core produces the canonical result and the CLI generates the styled report from it. Print absolute paths after each run; no separate aggregator or AI agent. Persist partial outcomes on failure/cancellation when feasible. Do not open a browser in noninteractive mode.

**10  /  V1 • PRODUCT CAPABILITIES**

# **Final review & evidence**

Final review belongs to the developer or external agent. The default interactive review surface is the automatically opened HTML report; in-app approval is not required.

| Check / ID | Acceptance criterion | Concise example |
| ----- | :---- | :---- |
| ☐AC-10.01 | User is able to review the final run summary and findings to inform the developer’s own review. | HTML report: failed checks, grouped findings and skipped reasons. |
| ☐AC-10.02 | User is able to see which checks were not performed and why. | Frontend build: not applicable; Security review: user-skipped. |
| ☐AC-10.03 | User is able to understand whether the selected verification completed and whether any findings or errors remain. | Execution: completed; unresolved findings: 2\. |
| ☐AC-10.04 | User is able to inspect the evidence supporting the reported outcomes. | Open referenced build log, test report or reviewer result. |
| ☐AC-10.05 | User is able to identify the local worktree, code revision and comparison context to which the result relates. | Repository/worktree, HEAD commit, base reference; indicate local changes if included. |
| ☐AC-10.06 | User is able to identify that verification evidence describes the evaluated code state, not subsequent edits. | Results identify the evaluated state; re-run after code changes. |
| ☐AC-10.07 | User is able to address findings outside Preflight and rerun the relevant checks. | Fix manager violation → rerun agentic checks. |
| ☐AC-10.11 | User is able to retrieve the final verification result for later review by a developer or their external agent. | preflight results \--run \<id\> \--open; no approval state. |
| ☐AC-10.12 | User is able to finish Preflight without fetching PRs or branches, creating worktrees, approving, creating, publishing or merging PRs. | Final report returned; external agent handles subsequent workflow. |

Completion: \_\_\_\_\_\_ / 9  \|  Record evidence against the AC IDs.

## **Examples**

The report opens automatically after an interactive run. External agents use JSON. The terminal gives status, locations and retrieval commands, not detailed final findings.  
Run completed with findings.  
JSON: \<absolute run directory\>\\result.json  
Report: \<absolute run directory\>\\report.html  
Reopen: preflight results \--open  
History: preflight results \--list

**11  /  V1 • ARCHITECTURE ACCEPTANCE**

# **Reusable Core & interface independence**

Approved architecture: Core owns execution, lifecycle notifications and authoritative results; CLI renders them.

| Check / ID | Acceptance criterion | Concise example |
| ----- | :---- | :---- |
| ☐AC-11.01 | User is able to invoke the orchestration engine independently of the CLI. | A test or alternate .NET host executes the same external pipeline. |
| ☐AC-11.02 | User is able to execute a complete pipeline without any attached UI or notification subscriber. | Headless run returns final step results. |
| ☐AC-11.03 | User is able to subscribe to pipeline lifecycle updates from an independent host. | Observe pipeline start, step start, completion and run completion. |
| ☐AC-11.04 | User is able to receive available step output updates while work is in progress. | Subscriber receives command output before StepCompleted. |
| ☐AC-11.05 | User is able to observe the same execution outcomes regardless of which interface subscribes. | CLI and headless host both report the same failed check. |
| ☐AC-11.06 | User is able to use a presentation layer to collect user selections and submit them to Core without duplicating execution logic. | CLI submits confirmed plan; Core executes it. |
| ☐AC-11.07 | User is able to obtain the authoritative step and run results directly from the orchestration engine. | A headless host receives findings even without a renderer. |
| ☐AC-11.08 | User is able to use the application across distinct projects without project-specific orchestration changes. | Same tool runs an API and a web-only external definition. |

Completion: \_\_\_\_\_\_ / 8  \|  Record evidence against the AC IDs.

## **Examples**

Run the same external configuration using the CLI and a headless .NET host. Both return equivalent verification outcomes and machine-readable results. No UI or subscriber is required to execute Core.  
Preflight.Core → step outcomes \+ events \+ final result  
Preflight.Cli  → selection \+ progress \+ presentation  
Future UI      → same Core, different presentation

**17  /  V1 • PRODUCT CAPABILITIES**

# **Documentation & pipeline onboarding**

New V1 requirements. Documentation is shipped with the tool or accessible directly from it. The developer’s agent uses it; no embedded setup agent is required.

| Check / ID | Acceptance criterion | Concise example |
| ----- | :---- | :---- |
| ☐AC-17.01 | User is able to access the shipped documentation without needing the Preflight source repository. | preflight docs → local or linked user guide. |
| ☐AC-17.02 | User is able to learn the purpose, intended workflow, scope and limitations of Preflight. | Guide: quality verification, not requirements sign-off or PR management. |
| ☐AC-17.03 | User is able to find supported invocation commands, configuration options and expected results. | run, plan, \--base, \--non-interactive, results \--open/--list/--run |
| ☐AC-17.04 | User is able to learn how to configure preparation, deterministic and agentic steps, path-based selection, order and failure handling. | Sample: npm ci → build → review; build failure stops. |
| ☐AC-17.05 | User is able to find complete example pipelines for different applications and technologies. | Web/.NET examples using the same installed executable. |
| ☐AC-17.06 | User is able to find examples of individual step outputs and the consolidated JSON result. | Step/final JSON, styled HTML, fixed root and discovery commands. |
| ☐AC-17.07 | User is able to learn how to create small, focused reviewer rule and guidance files using existing team skills or documentation. | Split existing backend skills into API, manager and accessor rule files. |
| ☐AC-17.08 | User is able to use the documentation with their own local agent to create or adapt a pipeline for a specified application. | “Set up Preflight for Sales using docs in EngineeringRules.” |
| ☐AC-17.09 | User is able to find guidance for authoring a brief external-agent skill that prepares a worktree and invokes Preflight. | Skill example: resolve draft PR → fetch refs → worktree → preflight run. |
| ☐AC-17.10 | User is able to use the documentation to troubleshoot invalid configuration, command failures and invalid reviewer output. | Guide: config validation error vs runtime failure vs findings. |

Completion: \_\_\_\_\_\_ / 10  \|  Record evidence against the AC IDs.

## **Examples**

See the next page for the external-agent onboarding and reusable skill example.  
preflight \--help  
preflight docs  \# illustrative entry point to shipped documentation

**17  /  V1 • PRODUCT CAPABILITIES**

# **Examples — project onboarding with an external agent**

Preflight documentation should explain the supported contract clearly enough for a developer or their coding agent to configure a real project.

## **A. Documentation contents**

The shipped guide covers setup/install/update, commands, configuration, preparation, applicability, fail-fast, focused rules, full real pipeline examples, fixed result storage, default HTML, JSON, history commands and troubleshooting. Examples span at least two applications.

## **B. Prompt to the developer’s own coding agent**

“Set up a Preflight pipeline for Sales using the existing frontend, API, manager, accessor and database standards in C:\\Engineering\\Rules. Use Preflight’s documentation. Include setup/build/test commands and separate focused code-quality reviews. Also create a brief skill that can prepare a draft PR worktree and invoke the pipeline.”

## **C. Expected external-agent workflow**

* Read the Preflight documentation and inspect the target application’s actual build, test and analysis commands.  
* Read existing skills and standards; derive focused rule/guidance files for each relevant review step.  
* Author an external pipeline definition and verify it using the documented validation or plan flow.  
* Create a small skill for the developer’s agent, including preparation and invocation examples.  
* Consume the printed JSON path or discover the run through results commands. Report findings to the developer; never require a browser in agent-driven runs.

## **D. Example external skill guidance**

When asked to run Preflight for a draft PR:  
1\. Resolve PR source/target refs using authorized tools.  
2\. Fetch required refs and create/reuse a local worktree.  
3\. Confirm the intended code state and local comparison ref.  
4\. Select the configured external pipeline for the project.  
5\. Run Preflight noninteractively in that worktree.  
6\. Read final JSON and report findings and failed/skipped steps.  
7\. Do not publish PRs or apply fixes without user direction.

The skill and generated project pipeline live outside the Preflight executable. This onboarding capability means useful documentation and examples, not a built-in AI configuration authoring engine or automatic PR management.

**18  /  V1 • PRODUCT CAPABILITIES**

# **Fixed result storage & automatic report**

Fixed result root and report-first UX are required. No output-root option or pipeline setting.

| Check / ID | Acceptance criterion | Concise example |
| ----- | :---- | :---- |
| ☐AC-18.01 | User is able to find all Preflight-generated evidence in a designated per-user directory outside the worktree, without configuring a path. | %LOCALAPPDATA%\\Preflight\\Runs; no results-root setting. |
| ☐AC-18.02 | User is able to retain run artifacts after the evaluated worktree is removed and after the installed tool is upgraded. | Remove temporary worktree → stored report and logs still open. |
| ☐AC-18.03 | User is able to discover related runs across linked worktrees without confusing unrelated repositories of the same name. | Two linked worktrees share history; a different clone has its own history. |
| ☐AC-18.04 | User is able to distinguish unique run folders and prevent prior results being reused as current evidence. | Run A and Run B have distinct run IDs, step files and logs. |
| ☐AC-18.05 | User is able to receive a styled, standalone HTML report for every finalized CLI run, including failures or graceful cancellation when storage permits. | result.json and report.html saved for completed/failed/cancelled run. |
| ☐AC-18.06 | User is able to have the HTML report open automatically after an interactive run, without selecting a menu option. | Run ends → report opens in default browser; no prompt. |
| ☐AC-18.07 | User is able to locate evidence from the final terminal status without a detailed findings dump. | Status, run ID, absolute folder/JSON/report paths; reopen/history commands. |
| ☐AC-18.08 | User is able to run Preflight noninteractively with the same report and JSON but no browser launch or prompt. | \--non-interactive → artifact paths and exit status only. |

Completion: \_\_\_\_\_\_ / 8  \|  Record evidence against the AC IDs.

## **Examples**

%LOCALAPPDATA%\\Preflight\\Runs\\  
  SalesCompletion-a82f19\\  
    \<unique-run-id\>\\  
      result.json  
      report.html  
      steps\\  
      logs\\  
      evidence/

**18  /  V1 • PRODUCT CAPABILITIES**

# **Report usability & run discovery**

Use the report for detailed review and the commands for discovery; no React or remediation in V1.

| Check / ID | Acceptance criterion | Concise example |
| ----- | :---- | :---- |
| ☐AC-18.09 | User is able to understand the verification outcome, execution context, total duration and step statuses from the report. | Summary: repository, branch/HEAD/base, 8 passed, 2 skipped, 1 finding. |
| ☐AC-18.10 | User is able to inspect detailed grouped findings and step evidence directly from the report. | Severity, source, rule, rationale, suggestion, skip reason, links to logs/raw results. |
| ☐AC-18.11 | User is able to read the styled report locally without a web server, network or unsafe rendering of untrusted output. | Open offline; HTML-looking log text displays literally. |
| ☐AC-18.12 | User is able to recover from browser-launch failure without losing evidence or changing the verification outcome. | Could not open report; exact path and reopen command printed. |
| ☐AC-18.13 | User is able to locate the most recent run for the current repository using a command. | preflight results → latest run ID, status and paths; clear no-history message. |
| ☐AC-18.14 | User is able to list prior runs with sufficient metadata to identify the intended result. | preflight results \--list → run ID, project/pipeline, time, outcome. |
| ☐AC-18.15 | User is able to locate any specific stored run from any directory, including after the worktree no longer exists. | preflight results \--run \<id\> → exact artifact paths. |
| ☐AC-18.16 | User is able to reopen an existing report on demand without rerunning checks. | preflight results \--open; \--run \<id\> \--open. |

Completion: \_\_\_\_\_\_ / 8  \|  Record evidence against the AC IDs.

## **Examples**

preflight results  
preflight results \--open  
preflight results \--list  
preflight results \--run \<id\>  
preflight results \--run \<id\> \--open

**19  /  V1 • PRODUCT CAPABILITIES**

# **Local tool packaging & upgrade**

The private local folder feed is the primary distribution and verification path. Preflight is the only newly authorized user-wide tool.

| Check / ID | Acceptance criterion | Concise example |
| ----- | :---- | :---- |
| ☐AC-19.01 | User is able to pack the application and its documentation into a versioned .NET tool package in a local folder feed. | dotnet pack … \-o C:\\NuGet\\Preflight \-p:PackageVersion=1.0.0 |
| ☐AC-19.02 | User is able to invoke preflight from any prepared worktree after user-wide installation without specifying an executable path. | preflight \--version; preflight run \--config Inventory.yaml |
| ☐AC-19.03 | User is able to update the installed tool from the same local feed to a newer version without credentials. | dotnet tool update \--global Preflight.Cli \--source \<feed\> \--version 1.0.1 |
| ☐AC-19.04 | User is able to use existing external configurations, documentation commands and previous results after upgrading. | Updated tool locates old run and runs the same pipeline. |

Completion: \_\_\_\_\_\_ / 4  \|  Record evidence against the AC IDs.

## **Example local lifecycle**

\$feed \= "\$env:LOCALAPPDATA\\Preflight\\Packages"  
dotnet pack \<CLI-project\> \-c Release \-o \$feed \`  
  \-p:PackageVersion=1.0.0  
dotnet tool install \--global Preflight.Cli \`  
  \--source \$feed \--version 1.0.0  
\# Pack a newer version, then:  
dotnet tool update \--global Preflight.Cli \`  
  \--source \$feed \--version 1.0.1  
preflight \--version  
Illustrative package identity/versions; the real commands must match the implementation. No NuGet sign-in, hosted feed upload, additional global tooling or manual PATH modification.

**12  /  PROJECT-DEFINED • EXAMPLE PIPELINE**

# **Pilot verification — build, tests & correctness**

Project-defined examples, not universal product requirements. Use project tools and focused rule files.

| Check / ID | Acceptance criterion | Concise example |
| ----- | :---- | :---- |
| ☐AC-12.01 | User is able to verify configured backend and frontend builds succeed. | Backend build: Passed; Frontend build: Passed. |
| ☐AC-12.02 | User is able to verify configured type checking, linting and static analysis. | TypeScript / ESLint / SonarQube results reported. |
| ☐AC-12.03 | User is able to detect unacceptable new compiler or analyzer warnings and rule suppressions. | Finding: new analyzer suppression without justification. |
| ☐AC-12.04 | User is able to verify the applicable backend, frontend and integration test suites pass. | Backend tests: 842 passed; integration tests: passed. |
| ☐AC-12.05 | User is able to verify relevant UI behavior with an existing real-browser test. | Mobile filter behavior validated in browser tests. |
| ☐AC-12.07 | User is able to identify missing edge cases, boundary values, and error paths. | Test quality: exact approval threshold not covered. |
| ☐AC-12.08 | User is able to identify unintended behavior changes relevant to code quality or correctness. | Correctness review: existing behavior broken by changed logic. |
| ☐AC-12.09 | User is able to determine whether regression coverage was added where needed. | Test quality: missing regression test for reported bug. |
| ☐AC-12.10 | User is able to evaluate whether tests assert meaningful behavior rather than implementation details. | Finding: test only checks that a helper was called. |
| ☐AC-12.11 | User is able to identify ineffective assertions, inappropriate mocks or weakened, skipped or removed tests. | Finding: assertion removed; mock hides failing behavior. |
| ☐AC-12.12 | User is able to evaluate coverage of new or changed functionality, especially critical business behavior. | Finding: new approval path has no test. |

Completion: \_\_\_\_\_\_ / 11  \|  Record evidence against the AC IDs.

## **Examples**

A project may include optional regression proof as a command or guided check. Test quality is in scope; work-item acceptance criteria verification is not.  
backend-tests → dotnet test  
frontend-tests → npm run test  
regression-proof → project-owned script or focused guidance

**13  /  PROJECT-DEFINED • EXAMPLE PIPELINE**

# **Pilot verification — architecture & simplification**

Project-defined examples, not universal product requirements. Existing team rules are the source of truth.

| Check / ID | Acceptance criterion | Concise example |
| ----- | :---- | :---- |
| ☐AC-13.01 | User is able to run an independently focused frontend standards review. | frontend-review → frontend.md |
| ☐AC-13.02 | User is able to run an independently focused API standards review. | api-review → api.md |
| ☐AC-13.03 | User is able to run an independently focused manager standards review. | manager-review → manager.md |
| ☐AC-13.04 | User is able to run an independently focused accessor standards review. | accessor-review → accessor.md |
| ☐AC-13.05 | User is able to run an independently focused database standards review. | database-review → database.md |
| ☐AC-13.06 | User is able to verify relevant testing standards and cross-layer dependency rules separately when configured. | architecture-tests; testing-review |
| ☐AC-13.07 | User is able to evaluate whether the implementation approach is justified and consistent with existing patterns. | Finding: new abstraction has no meaningful benefit. |
| ☐AC-13.08 | User is able to identify existing reusable functionality or a simpler equivalent implementation. | Simplifier: use existing validation instead of a new helper. |
| ☐AC-13.09 | User is able to identify redundant, duplicated, unused or speculative code. | Finding: duplicate condition and unused method. |
| ☐AC-13.10 | User is able to identify unnecessary abstraction, indirection or defensive checks. | Finding: wrapper delegates without adding behavior. |
| ☐AC-13.11 | User is able to evaluate naming, maintainability and consistency with established patterns. | Finding: ambiguous method name obscures business intent. |
| ☐AC-13.12 | User is able to review a dedicated simplification pass rather than relying on the architecture reviewer to cover it. | simplification-review → findings grouped separately. |

Completion: \_\_\_\_\_\_ / 12  \|  Record evidence against the AC IDs.

## **Examples**

Each review is narrowly scoped and gets its own rules and output. Add/remove checks externally without changing the engine.  
api-review        → api.md  
manager-review    → manager.md  
accessor-review   → accessor.md  
simplification    → simplification.md

**14  /  PROJECT-DEFINED • EXAMPLE PIPELINE**

# **Pilot verification — security & readiness**

Project-defined examples. These checks assess quality and risk, not PR descriptions or ticket completeness.

| Check / ID | Acceptance criterion | Concise example |
| ----- | :---- | :---- |
| ☐AC-14.01 | User is able to evaluate authentication and authorization for applicable changes. | Security finding: new endpoint lacks required authorization. |
| ☐AC-14.02 | User is able to evaluate validation at the appropriate application boundaries. | Finding: invalid input can reach persistence. |
| ☐AC-14.03 | User is able to identify exposure of sensitive information in code or logs. | Finding: access token written to debug output. |
| ☐AC-14.04 | User is able to evaluate database change safety, compatibility and data integrity. | Database reviewer: migration may remove required data. |
| ☐AC-14.05 | User is able to evaluate concurrency, transactions and failure handling where relevant. | Finding: related writes can partially commit. |
| ☐AC-14.06 | User is able to run existing dependency vulnerability checks when configured. | Dependency audit → unacceptable advisory reported. |
| ☐AC-14.07 | User is able to evaluate performance implications where applicable. | Finding: new per-item query in a large result loop. |
| ☐AC-14.08 | User is able to identify temporary, debugging or unrelated changes before review. | Finding: temporary console logging left in diff. |
| ☐AC-14.09 | User is able to check whether relevant documentation reflects the code change. | Finding: changed API contract not documented. |

Completion: \_\_\_\_\_\_ / 9  \|  Record evidence against the AC IDs.

## **Examples**

A security review and analyzer may report independently. The engine records the originating step and cited rule or evidence.  
dependency-audit → configured audit command  
security-review  → security.md  
readiness-review → debugging code, documentation drift

**15  /  V2+ • CANDIDATE ACCEPTANCE CRITERIA**

# **Future capabilities — not V1 release blockers**

Future candidates only. Do not implement these merely to satisfy the V1 checklist.

| Check / ID | Acceptance criterion | Concise example |
| ----- | :---- | :---- |
| ☐AC-15.01 | User is able to configure different AI providers and models for individual verification steps. | architecture: Codex; simplification: Claude. |
| ☐AC-15.02 | User is able to configure per-step reasoning effort where the selected provider supports it. | simplification.reasoning: high |
| ☐AC-15.03 | User is able to override supported model or reasoning choices during plan selection, if this UX is adopted. | Manager review → choose model before execution. |
| ☐AC-15.04 | User is able to customize supported model or other user defaults if a later configuration model is adopted. | User default: preferred model. Fixed V1 result root unchanged. |
| ☐AC-15.05 | User is able to execute explicitly independent checks in parallel while respecting configured dependencies. | Frontend and backend builds run concurrently. |
| ☐AC-15.06 | User is able to open selected final-review functionality in a React-based interface without replacing the Core engine. | Open results → browser-based findings view. |
| ☐AC-15.07 | User is able to select or deselect individual findings to address. | \[x\] Missing boundary test; \[ \] Rename method |
| ☐AC-15.08 | User is able to submit selected findings to a separate remediation agent. | Apply selected fixes → only selected findings sent. |
| ☐AC-15.09 | User is able to review remediation changes and rerun affected checks before deciding whether the changes are ready. | Updated diff → new verification → external developer review. |
| ☐AC-15.10 | User is able to capture a missed recurring review issue as a focused rule or executable check. | New review lesson → update manager.md or analyzer. |
| ☐AC-15.11 | User is able to evaluate reviewer behavior against known violations and corrected examples. | Evaluation: flags bad example; accepts corrected example. |
| ☐AC-15.12 | User is able to assess effectiveness and cost of Preflight over time using agreed metrics. | Recurring review findings, false positives, duration. |

Completion: \_\_\_\_\_\_ / 12  \|  Record evidence against the AC IDs.

## **Examples**

A future React results view can allow selected findings to be sent to a separate remediation agent. Parallel execution and multi-provider selection remain deferred.  
\[x\] Missing boundary test  
\[ \] Rename method  
Apply selected fixes → separate agent → rerun affected checks

**16  /  HANDOFF**

# **Release readiness & revision handoff**

Mandatory completion checklist. Every V1 criterion must have concrete evidence; complete the full manual verification gate in Implementation Guidance v0.5. Do not use a demonstration pipeline as a substitute.

## **End-to-end demonstrations**

☐  Full production-quality pipeline: real existing application, fresh worktree, actual builds, tests, analyses, independent quality reviews and report.  
☐  External agent: installed documentation, real pipeline/skill authoring, worktree preparation, noninteractive execution and JSON consumption.  
☐  Reuse: substantive second project, same installed tool, changed configuration/rules, no Core changes.  
☐  Fail-fast and continuation: invalid configuration blocks all commands; stopped vs continued step failure is recorded.  
☐  Reporting-only agents: independent focused reviews report structured findings, without source edits or remediation.  
☐  Results: fixed per-user storage, automatic HTML opening, useful final paths, history lookup, noninteractive no browser, partial results and no stale evidence.  
☐  Interface independence: same Core behavior without CLI or event subscribers.  
☐  Install and upgrade from local feed; existing configurations and prior results remain usable; docs match the installed version.

## **Open decisions for the implementation plan**

Exact configuration schema, command names, result contracts, retention policy and implementation mechanics remain flexible. Fixed root, default HTML, local feed, V1 scope and strict real-world verification are decided.

## **Revision changes**

v0.3 adds 20 V1 criteria (AC-18 and AC-19): fixed storage, automatic HTML report, result discovery, local-feed installation and update. Reverses earlier output-root and local-publish-only proposals; strengthens the mandatory real verification gate. Human approval remains external.  
Retired IDs (not reused): AC-06.05, AC-09.01, AC-09.02, AC-09.03, AC-09.04, AC-09.05, AC-09.06, AC-09.07, AC-09.08, AC-09.09, AC-09.10, AC-09.11, AC-10.08, AC-10.09, AC-10.10, AC-12.06, AC-14.10, AC-14.11. Section 09 is retired as a product checklist; red-green remains an optional example in Sections 05 and 12\. Section 17 uses new IDs for documentation.

## **Sign-off**

V1 criteria: \_\_\_\_\_\_ / 149    Pilot criteria: \_\_\_\_\_\_ / applicable  
Reviewed by: \_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_    Date: \_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_  
Evidence / work item: \_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_  
Source: Design and Requirements v0.3, Acceptance Criteria v0.2, Implementation Guidance v0.5 and approved December 9 revisions. No V2 implementation is required.