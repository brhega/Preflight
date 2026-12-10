**PRODUCT DESIGN & ENGINEERING REQUIREMENTS**

# **Preflight**

## *A pre-pull-request software quality verification pipeline*

Consolidated design baseline  \|  v0.3  \|  December 9, 2026

Status: V1 product baseline, revised after the first implementation. Use Acceptance Criteria v0.3 and Implementation Guidance v0.5 with this document.

## **Executive summary**

Preflight is a developer-initiated, configurable quality verification process that runs before PR publication. It combines deterministic checks and independent AI reviewers, giving developers the evidence needed for their own final review and approval outside the tool.

A .NET 10 modular monolith with an interface-independent Core and Spectre.Console CLI runs external definitions sequentially. Live terminal progress leads to an automatically opened styled HTML report; JSON and evidence are always persisted in a fixed per-user directory. A private local NuGet folder feed provides ordinary installed-tool invocation and upgrades.

## **Guiding statement**

Preflight does not need to be a particularly large application. It needs to be a reliable, extensible execution engine with a good developer experience.

The actual builds, tests, analyzers and AI reviews are delegated to existing tools wherever practical. Preflight is the coordination and verification layer, not a new AI coding harness or a replacement for CI and peer review.

## **How to use this document**

| Section | Contents |
| :---- | :---- |
| Part I • Product design (v0.1) | Goals, verification types, configurable pipeline, developer workflow, quality requirements, AI reviewers, rules, results, regression and future scope. |
| Part II • Architecture and UX (v0.2–0.3) | Core/CLI separation, sequential execution, notifications, external configuration, report-first results, fixed storage and local tool distribution. |
| Part III • Planning handoff | Consolidated decision register, scope boundaries, open questions, decision history and references. |

Consolidates the earlier product and architecture designs and the subsequent approved changes. The latest decisions supersede conflicting historical proposals, including in-app approval, built-in regression verification, output configuration and local-publish-only testing.

**PART I / PRODUCT DESIGN • V0.1**

# **1\. Purpose, goals and verification model**

## **1.1 Problem statement**

The team takes software quality seriously, but AI-assisted changes can arrive at review without sufficient proofreading, testing or simplification. Implementation speed increases while reviewers absorb preventable work. The team already documents lessons from code reviews; those lessons should become focused, reusable verification requirements rather than recurring comments.

Preflight supplies engineering backpressure: implementation creates changes; verification challenges them before publication. The goal is not to maximize AI findings, but to submit well-understood, appropriately tested, maintainable changes that allow peer reviewers to focus on meaningful engineering decisions.

## **1.2 Primary objectives**

* Improve the quality of published pull requests and reduce repetitive review comments.  
* Improve developer ownership and accountability, including for AI-generated code.  
* Detect insufficient tests, behavioral regressions, architecture violations, redundant code and unnecessary complexity.  
* Enforce project-specific standards through a consistent, repeatable proofreading process.  
* Keep the system reusable across repositories, architectures, technology stacks and AI providers.  
* Make verification transparent and capable of improving over time as the team learns.

## **1.3 Three verification types**

| Type | Responsibility and authority |
| :---- | :---- |
| Deterministic | Objective, reproducible checks: builds, tests, browser/integration tests, type checking, lint, static analysis, architecture tests, dependency checks and regression proof. Results must come from evidence, not AI assertions. |
| Agentic | Independent reasoning about correctness, coding standards, maintainability, simplification, tests, security and reliability. Findings are evidence-based and subject to developer judgment; work-item requirements checking is out of scope. |
| Human final approval | Developer reviews findings and diff, understands decisions and decides readiness outside Preflight. No approval prompt, approval state or publication gate inside the tool. |

## **1.4 Design principles**

Evidence over assertions; deterministic enforcement wherever practical; narrowly focused and independent AI verification; configuration over hardcoded project behavior; transparent execution; human ownership; avoid speculative abstractions and unnecessary infrastructure.

Preflight is a pre-publication quality process. Existing Azure DevOps PR validation, merge policies and peer review remain complementary safeguards; a dedicated PR publication command is not required.

**PART I / PRODUCT DESIGN • V0.1**

# **2\. Pipeline execution and configuration**

## **2.1 Developer workflow**

> > > 1. Developer or implementation agent finishes a change and invokes Preflight from the target project context.  
> > > 2. Preflight loads the external pipeline definition, inspects relevant changes and proposes applicable verification steps.  
> > > 3. Developer confirms or adjusts the proposed selection (or supplies a noninteractive plan).  
> > > 4. Core executes selected steps in the configured order, records state, captures output and aggregates findings.  
> > > 5. CLI displays live progress. On finalized interactive runs it automatically opens the styled HTML report, while printing only completion status, paths and retrieval commands. Noninteractive runs write the same artifacts without opening a browser.  
> > > 6. Developer reviews findings and code, addresses issues outside Preflight, reruns checks, and decides readiness before publishing through the existing workflow.

## **2.2 General-purpose, declarative pipeline**

Each project can define its own architecture, build and test commands, rules, checks, agents and output expectations. The same installed Preflight engine must support radically different projects without adding project-specific orchestration code. YAML is a promising option; the file format and schema remain open. The pipeline definition is external to the installed application.

| Potential step property | Purpose |
| :---- | :---- |
| ID, name, description | Identify the step and explain what it verifies. |
| Verification type | Deterministic or agentic; preparation is an early deterministic step. |
| Command, working directory | Execute existing tools in the appropriate project context. |
| Applicability | Describe when a check should be recommended. |
| Order / dependencies | Declared sequential order; prerequisites and configurable stop/continue on failure. Parallelism is deferred. |
| Rules / inputs | Supply focused instructions and relevant project context. |
| Output configuration | Expected tool-native result format and inputs; Preflight-owned artifact root is fixed and not configurable. |
| AI configuration (future) | Provider, model and reasoning options where supported. |

## **2.3 Command-driven execution**

The orchestrator should be able to invoke an existing deterministic command such as npm run build:Debug or dotnet test, or an agentic command such as codex exec. It owns execution state, rather than depending on an AI agent to remember every verification step. The engine should not need to understand the application language or implement the verification itself.

Initial execution is sequential per v0.2. The original v0.1 objective of configurable sequential/parallel execution remains a future capability, not a V1 scheduler requirement.

**PART I / PRODUCT DESIGN • V0.1**

# **3\. Change detection and developer selection**

## **3.1 Automatic applicability**

The engine should examine the Git diff and propose a relevant set of steps, using project-defined paths, layer boundaries, file types, shared dependencies and configuration changes. An API-only change may not need frontend builds or tests, provided that frontend contracts and shared dependencies are unaffected. Path matching alone should not imply that a cross-layer change is safe.

The initial plan is a recommendation. Before execution the developer should be able to select or deselect steps. Mandatory checks, skip justifications, dependency conflicts and the precise diff baseline remain design questions. A skipped check should be visible rather than silently treated as passed.

## **3.2 Pre-execution example**

PREFLIGHT  \|  feature/12345-order-validation  
Detected changes: API, Manager, Backend tests

DETERMINISTIC                       AGENTIC  
\[x\] Backend build                   \[x\] API architecture review  
\[x\] Backend tests                   \[x\] Manager architecture review  
\[ \] Frontend build                  \[ \] Accessor architecture review  
\[ \] Frontend tests                  \[x\] Code simplification  
\[x\] Regression verification         \[x\] Test quality review

7 of 10 checks selected  \|  Confirm to run

Illustrative selection only. The actual steps and defaults come from the external project definition.

## **3.3 Run visibility and outcome**

After confirmation, show real-time step status, counts, elapsed and per-step time, current activity and finding counts. Distinguish execution errors from successful reviews with findings. Detailed final findings belong in the default HTML report, not a terminal dump.

## **3.4 Evidence and human ownership**

The developer owns final approval outside Preflight. Evidence must identify the evaluated code/worktree and configuration, so subsequent changes cannot silently inherit old verification results. Persist run history outside the worktree.

**PART I / PRODUCT DESIGN • V0.1**

# **4\. Verification requirements catalog**

The following are detailed starting requirements for the team. They are examples of project-defined verification, not universally hardcoded checks.

## **4.1 Build and static analysis**

* Backend build succeeds; frontend production or configured build succeeds.  
* TypeScript type checking, ESLint and relevant static analysis pass.  
* No unacceptable new compiler/analyzer warnings or SonarQube violations.  
* No unauthorized analyzer or lint rule suppressions.

## **4.2 Functional correctness**

* All applicable backend and frontend tests pass.  
* Relevant integration and browser tests pass; real-browser verification is used for applicable UI behavior.  
* Relevant functionality and unintended behavioral changes are evaluated for code quality and correctness; work-item acceptance verification is outside Preflight’s scope.  
* Existing behavior is preserved where required; scope creep and unintended changes are avoided.  
* Relevant boundaries, edge cases, failure paths and error handling are addressed.

## **4.3 Regression and test quality**

* A regression test is added when applicable.  
* The test fails against the unfixed behavior for the expected reason and passes against the corrected behavior.  
* Tests verify meaningful behavior rather than merely implementation details.  
* Assertions are sufficient; mocks do not conceal the behavior being tested.  
* Existing tests are not weakened, skipped or removed without justification.  
* New or modified functionality has appropriate coverage, including critical business cases.

## **4.4 Architecture and coding standards**

Enforce the team’s documented standards at each relevant layer. The current team’s architecture includes frontend, API, manager, accessor and database layers. Each layer receives a separate, focused set of requirements and potentially its own review step. Testing standards and cross-layer dependencies can be checked separately.

* Frontend rules: component conventions, UI state, data access and dependency boundaries.  
* API rules: API responsibilities, request/response patterns, authorization and validation boundaries.  
* Manager rules: business behavior, orchestration and layer responsibilities.  
* Accessor rules: data access responsibilities and boundaries.  
* Database rules: data integrity, database change conventions and safety.

The layer examples are illustrative; use the team’s actual documented standards as the source of truth. No specific application rule has been invented or approved here.

**PART I / PRODUCT DESIGN • V0.1**

# **4\. Verification requirements catalog (continued)**

## **4.5 Maintainability and simplification**

* The implementation is appropriately scoped and the chosen approach is justified.  
* Existing reusable functionality and established patterns have been considered.  
* No unnecessary abstraction, indirection, defensive checks or speculative functionality.  
* No redundant logic, duplication, unused code or unrelated changes.  
* Naming communicates intent, and the solution is consistent with the codebase where appropriate.  
* A dedicated simplification pass considers whether the same behavior can be achieved with less code or complexity.  
* Significant trade-offs are visible and can be explained by the developer.

## **4.6 Security and reliability**

* Authentication and authorization are correct; inputs are validated at appropriate boundaries.  
* Sensitive information is protected and not exposed in code or output.  
* Database changes are safe and compatible; data integrity is protected.  
* Concurrency, transactions and failure handling are considered where applicable.  
* No unacceptable new dependency vulnerabilities.  
* Performance implications are assessed where applicable.

## **4.7 Developer readiness**

* The developer has reviewed the complete diff and understands the final change.  
* Unrelated, temporary and debugging code has been removed.  
* Relevant documentation and PR descriptions accurately reflect the implementation.  
* Verification evidence is available; findings and significant trade-offs have been reviewed.  
* The developer provides final human approval before publishing the PR.

## **4.8 Prefer the strongest practical enforcement**

| Mechanism | Use when |
| :---- | :---- |
| Compiler / type system | An invalid state or usage can be prevented directly. |
| Linters / analyzers | A rule is objective and mechanically detectable. |
| Architecture / behavior tests | Dependencies, structure or behavior can be verified reproducibly. |
| Focused AI reviewer | The requirement needs contextual reasoning or engineering judgment. |
| Human review | A decision needs accountability, trade-off evaluation or exception handling. |

Existing tools may include ESLint, Roslyn analyzers, SonarQube, architecture tests and browser tests. The team has not selected new mandatory verification tool dependencies as part of this design.

**PART I / PRODUCT DESIGN • V0.1**

# **5\. Specialized agents and focused rules**

## **5.1 Independent reviewers**

Use multiple small, independently invoked reviewers rather than one enormous proofreading prompt. Each should have a narrowly defined responsibility and receive only the instructions and context it needs. This improves focus, makes rules easier to maintain, and supplies targeted backpressure.

| Potential reviewer | Primary responsibility |
| :---- | :---- |
| Frontend | Frontend-specific standards. |
| API | API-specific standards and responsibilities. |
| Manager | Manager-layer standards and responsibilities. |
| Accessor | Accessor-layer standards and responsibilities. |
| Database | Database-specific standards and changes. |
| Simplification | Complexity, redundancy, unnecessary abstractions and alternatives. |
| Test quality | Test effectiveness, assertions, coverage and missing scenarios. |
| Correctness | Bugs, unintended behavior and edge cases. |
| Security / reliability | Authorization, data integrity, security and reliability concerns. |

## **5.2 Context and separation**

Supply the diff, relevant surrounding source, targeted rule files and useful verification results. Do not inherit the implementing agent’s entire conversation or assumptions. Do not make work-item acceptance criteria a required input.

V1 reviewers are independent and reporting-only by default; no automatic source changes or remediation. A separate, developer-selected remediation workflow remains V2.

## **5.3 Rules and lessons learned**

Use the team’s existing documented skills and standards as source material to create smaller, step-specific rule files. Keep frontend, API, manager, accessor, database, testing and simplification rules organized so developers can edit them easily and agents can parse and apply them accurately. Rule identifiers, examples and rationale are promising additions, not finalized formats. Prefer deterministic enforcement where practical; do not replace one large rule document with another large all-purpose prompt.

**PART I / PRODUCT DESIGN • V0.1**

# **6\. Structured findings and regression proof**

## **6.1 Structured verification output**

Preflight always emits canonical per-step and consolidated JSON and a CLI-generated static HTML report. Tool-native structured output may be configured per step, but Preflight’s result location is fixed. The orchestrator aggregates findings and outcomes without an additional AI agent.

Example agent result (illustrative schema):  
{  
  "check": "accessor-review",  
  "status": "findings",  
  "findings": \[{  
    "severity": "error", "ruleId": "ACC-004",  
    "file": "OrderAccessor.cs", "line": 87,  
    "description": "Business logic resides in the accessor.",  
    "recommendation": "Move the business decision to the manager.",  
    "ruleReference": "accessor-rules.md"  
  }\]  
}

The example rule is illustrative. Exact result schemas and provider output mappings remain implementation details. Missing or malformed required outputs and failed commands must never appear as a clean review. Structured output does not guarantee correct AI judgments.

## **6.2 Red-green regression verification**

Red-green regression proof is a project-defined verification example, not a built-in Preflight feature. A configured command or review can verify a regression test detects unfixed behavior and passes against corrected behavior.

| Phase | Required evidence |
| :---- | :---- |
| Red | Run the regression test against unfixed behavior; observe the expected behavioral failure. |
| Green | Run it against the corrected behavior; observe a pass. |
| After simplification | Re-run applicable verification when code changes, to confirm behavior remains correct. |

A compile error or unrelated failure is not valid red evidence. The project or external agent owns the regression script, worktree preparation and safe isolation; Preflight merely executes the configured step and records its evidence.

Mutation testing (e.g. Stryker.NET / StrykerJS) was discussed but is explicitly deferred. It is not a V1 requirement.

**PART I / PRODUCT DESIGN • V0.1**

# **7\. Future enhancements and continuous improvement**

## **7.1 Per-step AI configuration (V2 candidate)**

Support different AI providers, models and reasoning levels for each verification task. For example, a developer who implemented a change with Codex may choose Claude for an independent simplification review, while another reviewer uses Codex at a different reasoning level. Project defaults, user preferences and optional model selection before execution are promising. Do not couple the orchestration engine to a specific agent provider.

## **7.2 Interactive finding selection and remediation (V2)**

The V1 static HTML report is already the default findings experience. V2 may add React-based selection of findings and submission to a separate remediation agent; do not build that interface or automatic fixes in V1.

> > > 1. Execute verification and display findings.  
> > > 2. Developer selects issues to address; unselected items remain visible for review.  
> > > 3. A separate remediation agent receives the selected findings and applies changes to the developer’s branch.  
> > > 4. Re-execute affected checks and present updated results. Do not automatically reuse stale verification evidence after code changes.  
> > > 5. Developer reviews the updated diff and approves the final change.

## **7.3 Continuous improvement (V2)**

When human code review identifies a recurring issue missed by Preflight, capture the lesson and update the appropriate deterministic check, targeted rule, reviewer instruction or human checklist. Existing team documentation practices provide the foundation. Consider small positive and negative examples as evaluations for AI reviewers, allowing model or prompt updates to be assessed for missed violations and false positives.

| Potential measure | Why it matters |
| :---- | :---- |
| Recurring PR findings / misses | Measure gaps in verification and whether team knowledge is being enforced. |
| Findings caught before publication | Assess value delivered by the pipeline. |
| AI false positives | Avoid creating unnecessary developer work. |
| Review iterations / reviewer time | Determine whether the process reduces review burden. |
| Escaped defects / execution duration | Balance actual quality improvement with development cost. |

The continuous improvement mechanism is intentionally deferred until the basic pipeline works. Measurement details, evaluation suites and automated learning loops are not part of the initial implementation commitment.

**PART II / ARCHITECTURE DECISIONS • V0.2**

# **8\. Approved application architecture**

## **8.1 Technology direction**

Build a custom standalone .NET 10 application. Prefer built-in .NET libraries and CLI tooling for behavior; introduce dependencies only where they provide clear value. Use Spectre.Console for the initial terminal interface. Avoid a general-purpose workflow platform, custom AI harness, or unnecessary infrastructure. The exact libraries and implementation techniques beyond the approved technologies remain open.

## **8.2 Approved solution structure (logical solution folders)**

Preflight.slnx  
  Core/     Manager, Engine and Access Interface/Service pairs  
  CLI/      Preflight.Cli  
  Tests/    Core and CLI unit/integration test projects

Core is a modular monolith with the five named service boundaries in Implementation Guidance v0.5. Reusable public model definitions belong to their natural Interface projects. Future React functionality may be added independently.

## **8.3 Conceptual component boundaries**

| Component | Responsibility |
| :---- | :---- |
| External pipeline definition | Defines project-specific commands, steps, rules, applicability and result expectations. It does not live inside the application. |
| Preflight.Core | Interface-independent orchestration library. Loads the definition, plans and executes the selected pipeline, manages state and output, collects structured results and publishes notifications. |
| Preflight.Cli | Spectre.Console interaction, live progress, static HTML report generation/opening, help and result discovery. No pipeline decisions; no approval prompt. |
| Preflight.Tests | Tests orchestration behavior and other application capabilities; Core must be testable independently of presentation. |
| External tools / agents | Existing build tools, test frameworks, linters, Git and agent CLIs execute the verification work. |
| Future UI | Future interactive React enhancements, particularly finding selection and remediation; uses the same Core. |

## **8.4 Architectural invariant**

The orchestrator runs the pipeline. The interface responds to and works with the orchestrator.

Core must be reusable when moved into another host or executed without a UI. It must not reference Spectre.Console, React or presentation concepts. It should be possible to test a complete run with no attached user interface or event subscribers.

**PART II / ARCHITECTURE DECISIONS • V0.2**

# **9\. Responsibility split and orchestration**

| Responsibility | Core | CLI |
| :---- | :---- | :---- |
| Load and validate external definitions; inspect Git changes | Owns | Invokes |
| Determine recommended steps and validate selected plan | Owns | Presents / collects |
| Execute steps; track state, durations and outcomes | Owns | Displays |
| Capture command output and parse structured findings | Owns | Displays |
| Publish pipeline lifecycle notifications | Owns | Subscribes |
| Aggregate, persist and retrieve authoritative run evidence | Owns | Requests / consumes |
| Render prompts, panels, icons, tables and progress | None | Owns |
| Parse arguments, show status and open static report | None | Owns |
| Render HTML from canonical results; browser integration | None | Owns |

## **9.1 What powers the engine**

A deterministic software component—not a manager AI agent—controls the execution lifecycle. It interprets the external definition, starts external commands or agents, tracks completion, handles their outputs and returns results. The verification intelligence stays in the invoked tools and focused agents.

## **9.2 Simple execution model**

Start V1 with one step at a time, in a defined sequence. Sequential execution does not require blocking the interface: .NET asynchronous APIs may support responsive output streaming and cancellation while only one pipeline step executes at a time. Parallel execution remains a future capability, with dependencies and shared-resource safety to be designed when needed. An advanced DAG scheduler is not required initially.

## **9.3 Guardrails**

* Do not embed application-specific business logic or checks in the engine.  
* Prefer standard .NET functionality for orchestration, process execution, timing and results.  
* Keep the scheduler simple; do not introduce speculative abstractions or infrastructure.  
* Make the core testable without the CLI and allow future interfaces to reuse it.

Candidates previously discussed include System.Diagnostics.Process, System.Text.Json, Task/async/await, CancellationToken, Stopwatch, System.CommandLine and YamlDotNet. None of these specific implementation choices is finalized by this document.

**PART II / ARCHITECTURE DECISIONS • V0.2**

# **10\. Lightweight event-driven communication**

## **10.1 Publish/subscribe design influence**

Pipeline event definitions and publishing belong to Preflight.Core. The design should take inspiration from iDesign’s publish/subscribe principle: the publisher is decoupled from its subscribers. Use the simplest in-process notification mechanism that meets the requirements; the exact event contract and mechanism are implementation decisions. Do not introduce a generic distributed event bus, separate messaging project, message broker or event-sourcing system merely for progress reporting.

| Publisher | Notifications | Subscribers |
| :---- | :---- | :---- |
| Core orchestration engine | Pipeline lifecycle and step state/output updates | CLI renderer; future UI; optional logging or other consumers |

The engine owns state and final results. Subscribers observe progress and make presentation decisions; they do not determine whether a step passed or schedule the next step. The engine must execute correctly without subscribers.

## **10.2 Illustrative lifecycle events**

| Event (candidate) | Meaning |
| :---- | :---- |
| PipelineStarted | Pipeline execution has begun. |
| StepStarted | A selected step has started. |
| StepOutputReceived | A command has produced execution output. |
| StepCompleted | A step has finished, with outcome and evidence. |
| StepSkipped | A step was not executed; reason is available. |
| PipelineCompleted | Final execution results are available. |

Additional notifications for failures, findings and cancellation can be added if needed. Names and payloads are examples, not a fixed API. Completion can still report verification findings; the interface must not invent progress.

## **10.3 Live interface independence**

Spectre.Console owns rendering. It responds to events and displays updates using its prompts, panels, status indicators, live tables and progress widgets. A future React interface may consume the same underlying execution information. Rendering and concurrency behavior must be handled safely by the host interface; detailed C\# event and update mechanics are intentionally deferred.

**PART II / ARCHITECTURE DECISIONS • V0.2**

# **11\. Developer experience and distribution**

## **11.1 Initial CLI experience**

Use Spectre.Console to present recommended steps, allow developer changes, confirm the plan, and switch to a live execution display. The design should emphasize line-item status icons, colors, actual completion progress, total elapsed time, completed items, per-task durations, skipped items, findings and current activity. Detailed output and findings should be accessible.

PREFLIGHT  \|  Running verification            02:18 elapsed  
\[==========          \]  4 / 8 selected checks completed

OK    Backend build               Passed          12.4s  
OK    Backend tests               Passed          24.2s  
\--    Frontend build              Skipped             \-  
OK    API review                  Passed          31.8s  
\!     Manager review              2 findings      42.6s  
\--    Accessor review             Skipped             \-  
\>\>    Simplification              Running         27.0s  
..    Test quality                Waiting             \-  
..    Regression verification     Waiting             \-  
..    Security review             Waiting             \-

Current activity: Reviewing newly introduced abstractions

Concept mockup; a real interface will use icons and color (e.g. green pass, amber findings, red failure, blue running, gray skipped/waiting). Illustrative timings and counts do not represent an actual run.

## **11.2 Post-execution: report-first experience**

After an interactive run finalizes, automatically open a styled, self-contained local HTML report in the default browser. Do not prompt or print detailed final findings in the terminal. Every CLI run writes the same report; noninteractive runs never launch it. Future React remediation remains V2.

## **11.3 Installation and distribution**

Package Preflight as a .NET tool. Use a private folder-based NuGet feed on the developer’s machine for installation and updates without an account. The installed Preflight command is the normal workflow; local dotnet publish remains useful for debugging. No hosted publication or additional global tools.

dotnet tool install \--global Preflight.Cli \--source C:\\NuGet\\Preflight

Illustrative package ID and feed path. Preflight itself is the approved user-wide tool installation exception; no manual PATH changes or external feed credentials.

**PART II / APPROVED V0.3 DECISIONS**

# **11.4 Fixed result storage and discovery**

Results belong to the user, not to the repository or temporary worktree.

Use a single designated per-user application-data root: %LOCALAPPDATA%\\Preflight\\Runs on Windows. Neither pipeline configuration nor command-line options may change this root. Store each run in its own uniquely identified folder; retain results after worktree removal and tool upgrades.

%LOCALAPPDATA%\\Preflight\\Runs\\  
  SalesCompletion-a82f19\\  
    \<unique-run-id\>\\  
      result.json  
      report.html  
      steps\\  
      logs\\  
      evidence/

Group linked worktrees under a stable local repository identity, not merely the checkout folder name. Distinguish unrelated repositories with the same name. A run records the pipeline, worktree, source revision, comparison, local changes and time. The report and JSON are both discoverable by unique run ID.

## **Results commands (illustrative syntax)**

preflight results  
preflight results \--open  
preflight results \--list  
preflight results \--run \<id\>  
preflight results \--run \<id\> \--open

Default results locates the latest run for the current repository. List history for that repository; outside a repository, list all known runs. A specific run ID resolves from any directory, even if the original worktree is gone. Only an explicit open command launches a browser during retrieval.

Configured commands may create ordinary build outputs or dependencies as expected. Preflight-owned logs, reports and structured artifacts must not be placed in a repository. A failed report launch leaves the saved report and verification outcome intact.

**PART II / APPROVED V0.3 DECISIONS**

# **11.5 Report content and completion quality**

## **The default review surface**

The static HTML report presents an understandable run summary, all step outcomes and skip/failure reasons, duration, code/comparison context and grouped findings with severity, rule, source location, rationale and recommendation where supplied. Provide links to actual step evidence, raw tool output and logs. Make the report useful offline, without React, a server or an AI summarizer.

The terminal prints only the overall completion status, run ID, absolute results folder, JSON and report paths, and available results commands. The interactive CLI opens the report automatically after finalization, including failed runs when artifacts can be written. Noninteractive execution writes it without a browser. If opening fails, provide an actionable message and the exact path.

## **Real-world manual verification is a release gate**

The implementor must configure a production-quality example pipeline against a substantive existing application (or multiple real repositories), using actual setup, builds, tests, analyses and independent focused AI reviews. Exercise real source changes, detected defects, selection, failures, report consumption and installed-tool upgrades. Do not choose trivial commands, toy prompts, synthetic successful output or tiny fixtures to avoid substantive verification.

Retain reusable pipeline definitions, focused rule files, agent skill and observed evidence. Controlled test commands may supplement real scenarios for timeouts, cancellation or malformed output. Every mandatory scenario and applicable V1 acceptance criterion must pass with recorded evidence; a technical demonstration alone does not satisfy the definition of done.

See Implementation Guidance v0.5 for the complete mandatory procedure. No V2 capability is required to meet these V1 outcomes.

**PART II / ARCHITECTURE DECISIONS • V0.2**

# **12\. Command interface and external definitions**

## **12.1 Proposed command surface**

The command structure was accepted as a promising direction, not finalized syntax. A single entry point should support the complete interactive workflow. Developers or agents may also run deterministic or agentic checks independently.

| Candidate command | Purpose |
| :---- | :---- |
| preflight | Full interactive verification workflow. |
| preflight deterministic | Run deterministic checks only. |
| preflight agentic | Run agentic checks only. |
| preflight plan | Preview applicable steps. |
| preflight run \--non-interactive | Execute without prompts or browser launch; automatic JSON and HTML. |
| preflight results | Locate latest or prior run; explicit \--open, \--list, \--run \<id\>. |
| preflight docs | Discover command, pipeline, result and skill guidance. |

Noninteractive runs do not require prompts or browser interaction. No PR operations, branch fetching, worktree creation, work-item requirements checking, automatic fixes or in-app approval. The developer or external agent owns those activities.

## **12.2 External definition is an approved boundary**

Pipeline files do not live inside the installed Preflight application. The engine executes externally supplied definitions and can be reused by multiple projects. Configuration location, discovery, distribution, versioning, shared rules and overrides remain open. YAML remains a candidate, not a final decision.

## **12.3 Examples retained for implementation planning**

Deterministic: npm run build:Debug

Agentic (illustrative invocation with resolved run output):  
codex exec \--sandbox read-only \`  
  \--output-schema C:\\Rules\\review-schema.json \`  
  \-o \<run-directory\>\\evidence\\architecture.raw.json \`  
  "Review the diff using C:\\Rules\\architecture.md"

Commands are examples, not tested integrations. Resolve the run-directory token to the allocated per-user run folder; never create Preflight artifacts in the worktree. Exact token, config schema and command syntax are illustrative.

**PART III / PLANNING HANDOFF**

# **13\. Consolidated decision register**

Use this register as the controlling high-level baseline. It distinguishes approved decisions from accepted directions, open implementation details and deferred capabilities.

| Decision | Status / direction |
| :---- | :---- |
| Product purpose | Approved: developer-initiated pre-PR quality verification; no replacement of CI or human peer review. |
| Verification types | Approved: deterministic and reporting-only agentic; human final approval outside Preflight. |
| Reusable engine | Approved: generic across projects; configurable pipeline and focused per-layer rules. |
| Execution ownership | Approved: custom deterministic .NET 10 app; no primary AI orchestrator. |
| Technology principles | Approved: built-in .NET capabilities preferred; Spectre.Console for CLI presentation. |
| Solution structure | Approved: Core, CLI, Tests solution folders; five Core Interface/Service pairs. |
| Core / interface separation | Approved: reusable, UI-independent Core; event definitions and publishing in Core. |
| Execution order | Approved: sequential to start; parallel execution is future capability. |
| Events | Approved direction: lightweight event-driven notification; iDesign pub/sub is a design influence. |
| External pipeline definitions | Approved: not packaged inside the application; configuration format/location open. |
| Selection / live visibility | Approved: diff-based recommendations, developer selection, live terminal view. |
| Specialized agent reviews | Approved: independent, targeted agents; focused rule files; structured results. |
| Regression verification | Project-defined red-green example; no built-in regression subsystem. |
| Installation | Approved: installed .NET tool from private local folder feed; no hosted publication. |
| Command surface | Accepted: full/filtered, plan, noninteractive, docs, results discovery. Automatic JSON/HTML; no output flag or root override. |
| Graphical interface | V1 static HTML opens by default; React enhancements remain future. |
| Multi-provider/models, remediation, improvement | V2 candidates or deferred: per-step provider/model/reasoning selection, interactive fixes and feedback loops. |
| Mutation testing / PR publishing | Mutation testing deferred; dedicated PR publishing command not required. |
| Result storage / report | Approved: fixed per-user root outside repositories; isolated run history; automatic HTML report on interactive completion; noninteractive saves only. |
| Implementation verification | Approved: substantive real developer pipelines and all mandatory scenarios, recorded evidence against every V1 criterion. |

**PART III / PLANNING HANDOFF**

# **14\. Initial scope and open design questions**

## **14.1 V1 capability baseline**

V1: external configurable pipelines; diff-based recommendation and developer selection; sequential preparation, deterministic and independent reporting-only agentic checks; early validation, stop/continue, cancellation and structured evidence; live Spectre.Console progress; fixed per-user run history; default styled HTML report; JSON; retrieval commands; shipped docs/help and local NuGet tool installation/update. Final approval is external. Red-green remains a project-defined example.

Noninteractive and filtered invocations are supported. Defer parallelism, React/remediation, per-step provider/model selection UI, mutation testing and continuous-improvement machinery. Do not implement deferred items merely because examples describe them.

## **14.2 Open questions for the implementation plan**

| Area | Questions to resolve later |
| :---- | :---- |
| Configuration | File format and schema; external placement, discovery, distribution, sharing, inheritance, overrides and versioning. |
| Planning / applicability | Diff baseline and worktree state; changed paths and shared dependencies; mandatory steps, skip reasons and selection behavior. |
| Execution | Exact step ordering, failure handling, timeouts, cancellation, safe process lifecycle, working directories and concurrency later. |
| Events and UI | Notification API, event payloads, render behavior, access to detailed logs and findings. |
| Agent invocation | Initial agent CLI configuration, credentials/tool access, review scope and provider abstraction only as needed. |
| Result contracts | Exact schemas, severity and retention policy; fixed root and report-first experience are decided. |
| Regression proof | Project-owned regression procedure and applicability; no Core feature required. |
| Packaging and CLI | Exact package identity/versioning and command names; local folder feed is approved. |
| Testing and rollout | Execute the mandatory real-world verification procedure and record evidence for every V1 AC. |

Exact method signatures, file schemas, event payloads and presentation implementation remain flexible. The storage root, automatic report behavior, local distribution and verification gate are now explicit decisions.

**PART III / PLANNING HANDOFF**

# **15\. Decision history and reference material**

## **15.1 Decision history**

### **v0.1 — December 1, 2026 \| Product design and requirements**

Established the three verification types; configurable and reusable pipeline; live visibility; automatic and developer-controlled step selection; independent specialized AI reviewers; focused per-layer rule definitions; structured output; command-based steps; configurable execution order and future parallelization; red-green regression verification; deferred mutation testing; removed dedicated PR publication command; left placement and distribution unresolved; identified model/provider selection, remediation and continuous improvement as future enhancements.

### **v0.2 — December 2, 2026 \| Architecture decisions**

Approved the custom .NET 10 standalone application, built-in .NET tooling preference, Spectre.Console CLI, three-project structure, Core/CLI separation, Core-owned event notifications, lightweight iDesign-inspired publish/subscribe direction, initial sequential execution, external pipeline definitions, NuGet/.NET tool distribution and incremental React enhancements. The command interface was accepted as promising, not finalized.

### **v0.3 — December 9, 2026 \| Real-world usability and verification**

Reaffirmed V1 scope and the five-service modular Core; adopted local private folder feed and user-wide Preflight installation, fixed per-user result storage, report-first completion with automatic HTML opening, run-history discovery, and mandatory production-quality manual verification. Supersedes earlier local-publish-only and minimize-testing guidance.

## **15.2 References and design influences**

These resources were identified in the earlier research and discussion. They inform the design; they are not selected implementation dependencies or a fresh benchmark of available tooling.

**Dexter Horthy — AI Engineer Code 2026, backpressure —** [https\://ai.engineer/code/2026/talks/dexter-horthy\#section-5](https://ai.engineer/code/2026/talks/dexter-horthy#section-5)

**Superpowers — Verification Before Completion —** [https\://github.com/obra/superpowers/blob/main/skills/verification-before-completion/SKILL.md](https://github.com/obra/superpowers/blob/main/skills/verification-before-completion/SKILL.md)

**Superpowers — Requesting Code Review —** [https\://github.com/obra/superpowers/blob/main/skills/requesting-code-review/SKILL.md](https://github.com/obra/superpowers/blob/main/skills/requesting-code-review/SKILL.md)

**Google Engineering Practices — What to Look for in a Code Review —** [https\://google.github.io/eng-practices/review/reviewer/looking-for.html](https://google.github.io/eng-practices/review/reviewer/looking-for.html)

**Task — task runner considered during exploration —** [https\://taskfile.dev/](https://taskfile.dev/)

**Spectre.Console — approved CLI presentation library —** [https\://spectreconsole.net/](https://spectreconsole.net/)

**Microsoft — .NET command-line tooling —** [https\://learn.microsoft.com/en-us/dotnet/core/tools/](https://learn.microsoft.com/en-us/dotnet/core/tools/)

**SlopCodeBench — AI-generated code quality research —** [https\://www\.scbench.ai/](https://www.scbench.ai/)

Additional design influence: Juval Löwy / iDesign publish-subscribe messaging principles (decoupling publisher and subscriber). Use the principle without adopting unnecessary messaging infrastructure.

## **15.3 Implementation and verification**

Use Acceptance Criteria v0.3 and Implementation Guidance v0.5.

Audit and improve the existing implementation against all V1 criteria; verify using the installed tool and real developer workflows. Do not declare completion before the mandatory manual scenarios and evidence review are complete.