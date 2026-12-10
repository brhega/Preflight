**IMPLEMENTATION GUIDANCE  /  ARCHITECTURE BASELINE**

# **Preflight**

## *How to build a reusable pre-PR verification engine*

Version 0.5  \|  December 9, 2026  \|  Implementation guidance

## **Purpose**

Build a small, dependable .NET 10 modular monolith that runs externally defined quality pipelines for any local repository or prepared worktree. It executes existing deterministic tools and independent reporting-only AI reviewers, records evidence, and exposes results to clients. The product is a pipeline engine, not a new build system, coding agent, or pull request manager.

## **Design authorities**

| Baseline | How to use it |
| :---- | :---- |
| **Design and Requirements v0.3** | Product intent; approved external configuration, Core independence, fixed result storage, report-first completion and local feed distribution. |
| **Acceptance Criteria v0.3** | 149 V1 criteria; 32 project-defined examples; 12 deferred candidates. Mandatory implementation checklist. |
| **Latest architecture feedback** | Multiple Core projects; interface/service pairs; volatility-based decomposition; one client-facing entry point; project READMEs; zero CLI-driven Core design. |

V1 only. No PR operations or work-item acceptance checking; automatic JSON/HTML, preparation and failure handling; red-green as a configured example; reporting-only AI. Final human approval is external. The latest usability and verification decisions supersede earlier local-publish-only and workload-minimization guidance.

## **Non-negotiable architecture**

* Core can be used in-process by another host with no CLI, UI, or notification subscriber.  
* Prefer platform and package capabilities. Only Preflight-specific policy should require custom design.  
* Use a small number of service boundaries around independent sources of change, not a service for every requirement.  
* One deployable tool, sequential execution in V1, explicit dependencies, no distributed infrastructure.

This guide prescribes architecture and mandatory verification, not delivery phases. Local folder feed distribution is approved; do not publish externally or install any additional global tool. Preflight itself is the sole user-wide installation exception.

**01  /  ARCHITECTURE**

# **Decompose around volatility**

Use iDesign’s volatility-based decomposition and naming conventions \[1, 17\]: Managers describe a family of use cases, Engines describe the encapsulated activity, and Access services describe the resource provided—not its storage technology. Microsoft’s monolithic architecture principles support isolating application policy from infrastructure and presentation \[2\].

## **Approved Core service boundaries**

| Boundary | Volatility it isolates | Stable responsibility |
| :---- | :---- | :---- |
| **PipelineManager** | Sequence and composition of pipeline use cases. | Entry point; validate, plan, run, publish lifecycle events. |
| **ExecutionEngine** | Execution activity, policy and mechanisms. | Interpret definitions, recommend checks, execute steps, interpret and aggregate results. |
| **PipelineAccess** | Access to pipeline definitions and associated inputs. | Retrieve definitions, referenced rule/schema resources; no policy. |
| **RunAccess** | Access to execution evidence. | Store/retrieve run records, logs, result artifacts and history at the fixed per-user root. |
| **SourceAccess** | Access to source code context. | Resolve workspace, revisions and changed paths; no selection policy. |

These Access boundaries are resource-oriented, not a service per action. Use ordinary internal classes for implementation details. Do not introduce a command-execution service solely to wrap Process; it belongs inside the ExecutionEngine.

## **Validate the decomposition against change**

| Likely change | Where it should be absorbed |
| :---- | :---- |
| **Add a build, lint, test or reviewer step.** | External pipeline and rules; no Core change. |
| **Support another AI CLI.** | Configured command and result mapping. |
| **Change selection or failure policy.** | ExecutionEngine; Manager only if workflow changes. |
| **Change file formats or evidence storage.** | Relevant Access implementation; Engine only for semantic changes. |
| **Change Git command or comparison mechanics.** | SourceAccess; Engine for recommendation policy. |
| **Parallelism or future React UI.** | Manager/Engine or a new client respectively. |

Split only for a demonstrated independent axis of change. Do not create BuildEngine, TestEngine, AgentReviewEngine or ConfigurationManager; no FileSystemAccess or YamlAccess. Add no service for each new feature.

**02  /  SOLUTION**

# **Visual Studio solution and references**

Use SDK-style .NET 10 projects in a single Visual Studio solution. .NET 10 defaults to the SLNX solution format; Microsoft supports logical solution folders via dotnet sln add \--solution-folder \[3\]. Choose SLN instead only if existing tooling requires it. The physical source directories may mirror the logical solution folders.

Preflight.slnx  
├── Core/                                  \[solution folder\]  
│   ├── Preflight.Core.Manager.Pipeline.Interface  
│   ├── Preflight.Core.Manager.Pipeline.Service  
│   ├── Preflight.Core.Engine.Execution.Interface  
│   ├── Preflight.Core.Engine.Execution.Service  
│   ├── Preflight.Core.Access.Pipeline.Interface  
│   ├── Preflight.Core.Access.Pipeline.Service  
│   ├── Preflight.Core.Access.Run.Interface  
│   ├── Preflight.Core.Access.Run.Service  
│   ├── Preflight.Core.Access.Source.Interface  
│   ├── Preflight.Core.Access.Source.Service  
│   ├── Preflight.Core.Contracts           \[if needed\]  
│   └── Preflight.Core.Composition         \[if needed\]  
├── CLI/  
│   └── Preflight.Cli  
└── Tests/  
    ├── Preflight.Core.UnitTests  
    ├── Preflight.Core.IntegrationTests  
    └── Preflight.Cli.UnitTests

Each project has a .csproj and README.md. Contracts and Composition are optional support libraries, not behavioral services. Omit either if contract ownership and wiring stay clear without it.

## **Dependency rules**

| Project or layer | Allowed production references |
| :---- | :---- |
| **CLI** | Manager.Interface and exposed contract types; Composition for wiring only. No direct Engine or Access calls. |
| **Manager.Service** | Own Interface; Engine.Interface; Access interfaces; shared Contracts. |
| **Engine.Service** | Own Interface; Access interfaces only if needed; shared Contracts. |
| **Access services** | Own Interface; platform/tool libraries; shared Contracts. No peer service calls. |
| **Interface projects** | Permitted lower-level Interface projects for contract types; shared Contracts only if needed. No implementation or UI references; no cycles. |
| **Composition / Tests** | Composition wires concrete implementations; Tests reference targets under test. Neither owns workflow logic. |

Enforce an acyclic project graph: no concrete cross-service dependencies, upward calls, peer service calls or Core reference to CLI/Spectre. All services execute in-process.

**03  /  CORE CONTRACTS**

# **Manager: the public entry point**

## **Preflight.Core.Manager.Pipeline.Interface**

Defines the client-facing contract for Validate, Plan, Run and result/history retrieval use cases. A headless client need not understand Git, process execution, policy or storage. Report rendering and opening are client responsibilities.

* Accept neutral requests: target workspace, external definition location, comparison reference, optional execution filter/selected step IDs, cancellation and optional progress observation.  
* Return typed, immutable or read-only validation, plan and run results. Expose lifecycle notifications through this boundary. Do not expose terminal markup, CLI switches, process handles, YAML parser objects or provider-specific SDK types.  
* Keep operations asynchronous where they involve I/O. A consumer can obtain the final result without receiving notifications.

## **Preflight.Core.Manager.Pipeline.Service**

Owns the WHAT: the sequence in which a pipeline use case composes Engine and Access operations. Use one PipelineManager initially. Its methods should read like a concise workflow and should not contain algorithms for Git diff, schema parsing, process launching, rule matching, or result formatting.

| Use case | Illustrative collaboration |
| :---- | :---- |
| **Validate** | Acquire definition and local resource facts through Access; ask Engine to validate; return diagnostics without executing configured commands. |
| **Plan** | Obtain source/comparison facts; ask Engine to validate and recommend an ordered plan. |
| **Run** | Revalidate plan/context, initialize evidence, call Engine for each eligible step in order, persist results through RunAccess, publish lifecycle notifications, return aggregate. |
| **Results / history** | Resolve source identity when applicable; ask RunAccess for latest/list/specific run records and neutral artifact locations; return data without rendering. |

## **Core contract shapes (conceptual)**

| Contract | Carries |
| :---- | :---- |
| **Pipeline request** | Config path, worktree root/context, local base reference; optional requested subset. |
| **Validation result / plan** | Diagnostics, resolved context, ordered steps, recommended selections and reasons; no rendering details. |
| **Run request** | Validated plan or equivalent validated input, selected step IDs, cancellation; optional observer. |
| **Step result / run result** | Execution outcome, verification outcome, timing, findings, reasons, evidence references, run identity and code context. |
| **Pipeline notification** | Run/step ID, event kind, timestamp, neutral status or data; never CLI widgets. |

Do not require an extra facade that simply forwards every Manager call. The Manager interface is the Core entry point. The proposed Composition project provides wiring, not another application layer.

**04  /  CORE CONTRACTS**

# **Engine and resource access**

## **ExecutionEngine — Interface and Service**

The Engine owns the HOW: definition interpretation, semantic validation, applicability and selection policy, generic command execution, outcome classification, stop/continue policy and aggregation. Its activity is execution of a configured pipeline, not the application-specific quality rules. The Manager owns the sequence of use cases and steps.

* Interface: typed pipeline facts, requests and outcomes. Keep policy calculations independently testable; isolate process launching and output capture in internal implementation components. No public process handles or UI types.  
* Use maintained parsers and validators for syntax/schema; keep parser types private. PipelineAccess retrieves definitions and referenced resources; SourceAccess supplies source facts. The Engine decides their meaning.  
* One generic step model for any language or reviewer. Use existing .NET process APIs; no separate service per tool, command type or step.

## **Access services — Interface and Service pairs**

Name each pair for the resource it provides. Interface projects own the public service contract: interfaces, reusable resource models, criteria, enums and related types. Service projects encapsulate access mechanics. Neither makes pipeline decisions. See the following contract examples.

| Service | Resource responsibility |
| :---- | :---- |
| **PipelineAccess** | Retrieve external pipeline definition and associated configuration/rule/schema resources. Hide file locations and retrieval mechanics behind the contract. |
| **RunAccess** | Initialize isolated run storage; persist/retrieve step and final JSON, raw reports and logs. Hide storage layout and file operations. |
| **SourceAccess** | Provide local workspace identity, revisions and changed paths. Encapsulate Git command details; never fetch or modify branches. |

Access returns facts or explicit errors. The Manager can call the Engine or Access directly; the Engine can call Access when needed. Avoid peer dependencies. Process output is returned/streamed by the Engine; RunAccess owns its durable evidence.

## **Core.Contracts and Core.Composition**

Contracts: prefer the owning Interface project for every public resource or activity model. Reuse those types through permitted Interface references. An optional Core.Contracts project is reserved for genuinely cross-cutting values with no natural service owner, or a demonstrated dependency-cycle problem; do not move ordinary pipeline, source, run, plan or finding models there by default. No UI types or generic repositories.

Composition: use Microsoft.Extensions.DependencyInjection, constructor injection and normal lifetime/disposal semantics \[4\]. Provide a simple registration method so other hosts can build Core. Keep run state scoped to a run, not mutable singletons. A Generic Host is optional if lifecycle/configuration/logging features are useful; no hosted service or worker is required.

**04A  /  INTERFACE PROJECTS**

# **Contracts have a natural owner**

An Interface project is the complete public contract of its service, not merely a collection of C\# interface declarations. It owns the public classes, records, criteria, enums, requests, results and event types that consumers need to communicate with the service.

## **Mandatory contract ownership rules**

* Define public resource models in the relevant Access.Interface project; define activity models in Engine.Interface; define use-case requests and lifecycle notifications in Manager.Interface.  
* Reuse an existing owned contract in consumers. Do not create separate PipelineDefinition, SourceChangeSet, StepResult or Finding classes in each layer to represent the same concept.  
* Contract types must be technology-neutral, small and meaningful. Keep YAML/JSON parser objects, Git output parsing, process handles, persistence implementations and presentation models out of Interface projects.  
* Use one public type per appropriately named .cs file as the default. Public data types may be records or classes with init-only/read-only properties where appropriate. Do not require a separate mapping class when the same contract is sufficient.  
* Use lower-level Interface project references for shared types where permitted by the dependency graph. Never reference another service implementation or create circular project references. Core.Contracts is optional, not the default home for reusable objects.

## **Ownership examples**

* Access.Pipeline.Interface owns PipelineDefinition, PipelineStep and FailureBehavior.  
* Access.Source.Interface owns SourceRepository, SourceChangeCriteria and SourceChangeSet.  
* Access.Run.Interface owns RunResult, StepResult, Finding and related outcome values.  
* Engine.Execution.Interface owns ExecutionPlan, PlannedStep and validation diagnostics.  
* Manager.Pipeline.Interface owns pipeline use-case requests and lifecycle notification contracts.

The next pages contain illustrative, deliberately partial C\# examples. Namespaces, using statements and unrelated fields are omitted. The implementor must refine the contracts to satisfy the acceptance criteria; do not treat these examples as a frozen API or exhaustive schema.

**04B  /  INTERFACE PROJECTS**

# **PipelineAccess — definition contracts**

Owns the neutral representation of a pipeline and its referenced resources. The implementation retrieves and deserializes them; the Engine validates and interprets them.

Representative files: IPipelineAccess.cs, PipelineDefinition.cs, PipelineStep.cs, PipelineStepType.cs, FailureBehavior.cs. Each project also has its own .csproj and README.md.

// IPipelineAccess.cs  
public interface IPipelineAccess  
{  
    Task\<PipelineDefinition\> GetPipelineAsync(string path,  
        CancellationToken cancellationToken \= default);  
}

// PipelineDefinition.cs  
public sealed record PipelineDefinition  
{  
    public required string Name { get; init; }  
    public string? BaseReference { get; init; }  
    public required IReadOnlyList\<PipelineStep\> Steps { get; init; }  
}

// PipelineStep.cs  
public sealed record PipelineStep  
{  
    public required string Id { get; init; }  
    public required string Name { get; init; }  
    public required string Executable { get; init; }  
    public IReadOnlyList\<string\> Arguments { get; init; } \= \[\];  
    public PipelineStepType Type { get; init; }  
    public FailureBehavior OnFailure { get; init; }  
    public string? WorkingDirectory { get; init; }  
    public string? ResultFile { get; init; }  
    public IReadOnlyList\<string\> ChangedPaths { get; init; } \= \[\];  
}

// PipelineStepType.cs  
public enum PipelineStepType { Deterministic, Agentic }  
// FailureBehavior.cs  
public enum FailureBehavior { Stop, Continue }

The executable/argument separation follows the process guidance in this document. Rule and schema resource references, timeouts and prerequisites can be added to these owned contracts as needed. There is no YamlDotNet dependency in this public API.

**04C  /  INTERFACE PROJECTS**

# **SourceAccess — source contracts**

Owns local repository facts and query criteria. Consumers can request a change set without parsing Git output or knowing how Git was invoked.

Representative files: ISourceAccess.cs, SourceRepository.cs, SourceChangeCriteria.cs, SourceChangeSet.cs, SourceChange.cs, SourceChangeType.cs. Each project also has its own .csproj and README.md.

// ISourceAccess.cs  
public interface ISourceAccess  
{  
    Task\<SourceRepository\> GetRepositoryAsync(string path,  
        CancellationToken cancellationToken \= default);  
    Task\<SourceChangeSet\> GetChangesAsync(SourceChangeCriteria criteria,  
        CancellationToken cancellationToken \= default);  
}

// SourceRepository.cs  
public sealed record SourceRepository(  
    string RootPath, string? Branch, string Commit);

// SourceChangeCriteria.cs  
public sealed record SourceChangeCriteria  
{  
    public required string RepositoryPath { get; init; }  
    public required string BaseReference { get; init; }  
    public bool IncludeUncommittedChanges { get; init; } \= true;  
}

// SourceChangeSet.cs  
public sealed record SourceChangeSet(  
    string BaseCommit, string HeadCommit,  
    IReadOnlyList\<SourceChange\> Changes);

// SourceChange.cs  
public sealed record SourceChange(  
    string Path, SourceChangeType ChangeType,  
    string? PreviousPath \= null);

// SourceChangeType.cs  
public enum SourceChangeType { Added, Modified, Deleted, Renamed }

The Engine consumes SourceChangeSet when evaluating applicability. BaseCommit represents the comparison starting point (the merge base for branch comparison); the full contract should retain the resolved target revision and dirty-worktree evidence as described in the Git comparison section. SourceAccess reports facts; it does not choose steps, fetch branches or create worktrees.

**04D  /  INTERFACE PROJECTS**

# **RunAccess — result contracts**

Owns reusable data representing execution evidence. Engine produces these models; Manager coordinates persistence and retrieval; clients display them. RunAccess owns the fixed storage and run-history access, not presentation.

Representative files: IRunAccess.cs, RunResult.cs, StepResult.cs, Finding.cs, FindingSeverity.cs, ExecutionStatus.cs, VerificationOutcome.cs; add neutral run-history query/summary contracts here if needed. Each project has its own .csproj and README.md.

// IRunAccess.cs  
public interface IRunAccess  
{  
    Task SaveStepResultAsync(Guid runId, StepResult result,  
        CancellationToken cancellationToken \= default);  
    Task SaveRunResultAsync(RunResult result,  
        CancellationToken cancellationToken \= default);  
    Task\<RunResult?\> GetRunResultAsync(Guid runId,  
        CancellationToken cancellationToken \= default);  
}

// RunResult.cs  
public sealed record RunResult  
{  
    public Guid RunId { get; init; }  
    public required string PipelineName { get; init; }  
    public DateTimeOffset StartedAt { get; init; }  
    public DateTimeOffset CompletedAt { get; init; }  
    public ExecutionStatus Status { get; init; }  
    public VerificationOutcome Outcome { get; init; }  
    public required IReadOnlyList\<StepResult\> Steps { get; init; }  
}

// StepResult.cs  
public sealed record StepResult  
{  
    public required string StepId { get; init; }  
    public ExecutionStatus Status { get; init; }  
    public VerificationOutcome Outcome { get; init; }  
    public int? ExitCode { get; init; }  
    public TimeSpan Duration { get; init; }  
    public string? Reason { get; init; }  
    public IReadOnlyList\<Finding\> Findings { get; init; } \= \[\];  
}

Run creation, artifact references, raw logs, source identity and schema version are additional parts of the full RunAccess contract. The example is deliberately abbreviated; it does not replace the result requirements.

**04E  /  INTERFACE PROJECTS**

# **RunAccess — findings and outcomes**

The finding model is a reusable public object, not an internal reviewer DTO or a CLI view model. Separate execution state from verification outcome: a reviewer can complete successfully and still report a violation.

// Finding.cs  
public sealed record Finding  
{  
    public required string Description { get; init; }  
    public FindingSeverity Severity { get; init; }  
    public string? RuleId { get; init; }  
    public string? RuleReference { get; init; }  
    public string? File { get; init; }  
    public int? Line { get; init; }  
    public string? Recommendation { get; init; }  
}

// FindingSeverity.cs  
public enum FindingSeverity { Unspecified, Info, Warning, Error }

// ExecutionStatus.cs  
public enum ExecutionStatus  
{  
    Pending, Running, Completed, Skipped,  
    Cancelled, TimedOut, ExecutionError  
}

// VerificationOutcome.cs  
public enum VerificationOutcome  
{  
    NotEvaluated, Passed, Failed, Findings  
}

## **Reuse the same instance shape throughout Core**

// Engine produces the owned result; Manager persists it.  
StepResult result \= await engine.ExecuteStepAsync(step, cancellationToken);  
await runAccess.SaveStepResultAsync(runId, result, cancellationToken);

The CLI receives the returned RunResult and renders its StepResult and Finding objects. It does not need CliFinding, EngineFinding and RunAccessFinding equivalents. Raw provider-specific output can be interpreted in the Engine and persisted separately as evidence; do not make the public model depend on a provider response type.

**04F  /  INTERFACE PROJECTS**

# **ExecutionEngine — activity contracts**

Owns how execution is planned and performed. Its interface can use the models from Access.Pipeline.Interface, Access.Source.Interface and Access.Run.Interface directly, while defining its own activity-specific types.

Representative files: IExecutionEngine.cs, ExecutionPlan.cs, PlannedStep.cs, PipelineValidationResult.cs, PipelineValidationError.cs. Each project also has its own .csproj and README.md.

// IExecutionEngine.cs  
public interface IExecutionEngine  
{  
    PipelineValidationResult Validate(PipelineDefinition pipeline);  
    ExecutionPlan CreatePlan(PipelineDefinition pipeline,  
        SourceChangeSet? changes);  
    Task\<StepResult\> ExecuteStepAsync(PlannedStep step,  
        CancellationToken cancellationToken \= default);  
}

// ExecutionPlan.cs  
public sealed record ExecutionPlan(  
    PipelineDefinition Pipeline,  
    SourceChangeSet? Changes,  
    IReadOnlyList\<PlannedStep\> Steps);

// PlannedStep.cs  
public sealed record PlannedStep(  
    PipelineStep Definition,  
    bool IsRecommended,  
    string Reason);

// PipelineValidationResult.cs  
public sealed record PipelineValidationResult(  
    IReadOnlyList\<PipelineValidationError\> Errors);

// PipelineValidationError.cs  
public sealed record PipelineValidationError(  
    string Message, string? StepId \= null);

## **Contract responsibilities**

Validation of local resources, resolved execution context, step output callbacks and final result aggregation also belong in the full Engine/Manager collaboration. The sample shows ownership and reuse, not all required operations. Keep command execution mechanics and selection algorithms private to the Engine.Service project.

**04G  /  INTERFACE PROJECTS**

# **PipelineManager — use-case contracts**

The Manager exposes Core to any client. It accepts neutral inputs, returns plans and results, exposes history retrieval and publishes lifecycle notifications. Public contracts may reuse lower-level Interface types.

Representative files: IPipelineManager.cs, PipelineRequest.cs, PipelineRunRequest.cs, PipelineEvent.cs. Each project also has its own .csproj and README.md.

// IPipelineManager.cs  
public interface IPipelineManager  
{  
    event EventHandler\<PipelineEvent\>? EventPublished;  
    Task\<PipelineValidationResult\> ValidateAsync(PipelineRequest request,  
        CancellationToken cancellationToken \= default);  
    Task\<ExecutionPlan\> PrepareAsync(PipelineRequest request,  
        CancellationToken cancellationToken \= default);  
    Task\<RunResult\> RunAsync(PipelineRunRequest request,  
        CancellationToken cancellationToken \= default);  
}

// PipelineRequest.cs  
public sealed record PipelineRequest(  
    string ConfigurationPath, string RepositoryPath,  
    string? BaseReference \= null);

// PipelineRunRequest.cs  
public sealed record PipelineRunRequest(  
    ExecutionPlan Plan, IReadOnlyList\<string\> SelectedStepIds);

// PipelineEvent.cs (illustrative minimal notification)  
public sealed class PipelineEvent : EventArgs  
{  
    public required Guid RunId { get; init; }  
    public required string Kind { get; init; }  
    public string? StepId { get; init; }  
    public StepResult? Result { get; init; }  
}

## **Dependency and integration guardrail**

Manager.Interface may reference Engine.Interface and Access.Run.Interface. Engine.Interface may reference all Access interfaces. Add latest/list/specific-run queries using RunAccess-owned contracts; examples are not exhaustive. Only Manager operations drive Core from a client. Define contracts and READMEs first; no UI or implementation references.

**05  /  WORKFLOW**

# **Run and notification model**

Sequential execution is the approved V1 behavior. Use asynchronous .NET I/O while only one pipeline step executes at a time. Do not build a DAG scheduler. The Manager expresses the sequence; the Engine owns execution activities and decisions; Access encapsulates resources.

## **One authoritative run lifecycle**

Manager.Plan(request)  
  → PipelineAccess \+ SourceAccess: definition and context  
  → ExecutionEngine: validate and recommend plan  
  ← Plan with explanations

Manager.Run(confirmed request)  
  → Revalidate plan / context; RunAccess initializes evidence  
  → For each eligible selected step, in declared order:  
      ExecutionEngine: invoke command; interpret outcome  
      RunAccess: persist step result and evidence  
  → ExecutionEngine: aggregate outcomes  
  → RunAccess: persist final result  
  ← Run result and artifact locations

The Manager publishes neutral lifecycle events at meaningful transitions. Process output may be forwarded while a command is running. The Engine and Access do not own a public event bus; they return facts or report output through the call in progress. This is an in-process application of publish/subscribe, not event sourcing.

| Event examples | Meaning |
| :---- | :---- |
| **PipelineStarted / StepStarted** | Run begins / selected command begins. |
| **StepOutputReceived** | Available diagnostic output; optional and bounded for clients. |
| **StepCompleted / StepSkipped** | Authoritative recorded outcome or explicit reason no execution occurred. |
| **PipelineCompleted** | Final outcome and result location; also on a normal failure or cancellation. |

Use ordinary .NET events or a small per-run progress callback. C\# event handlers can run synchronously on the publisher’s thread; do not assume they are isolated or thread-safe. Ensure delivery failures cannot cause a successful check to be misclassified or prevent evidence finalization. The CLI must serialize rendering updates. Add a Channel only if needed for that client’s update loop; no generic message broker.

## **State is not presentation**

Model execution (waiting, running, completed, not run, cancelled, error) separately from verification (passed, findings, failed, not evaluated). A reviewer may complete successfully and still report findings. The engine also distinguishes user-skipped, not applicable, blocked after failure and unknown context. Return durable state; events are notifications, not the sole source of truth.

**06  /  CONFIGURATION**

# **External definitions and local context**

The installed executable must contain no project-specific active pipeline. Choose a simple declarative format: YAML with YamlDotNet is a reasonable candidate, or JSON with System.Text.Json if the team values fewer dependencies. No format is finalized. Use a versioned, documented schema; require unique IDs and fail on unknown critical fields or unsupported versions.

## **Minimum definition semantics**

| Field concept | Purpose |
| :---- | :---- |
| **Identity, type, order** | Step ID, display name/description, deterministic or agentic, declared sequence. Preparation is a normal early step. |
| **Command and working directory** | Executable plus arguments; explicit shell/script when needed; working directory resolved relative to target workspace. |
| **Applicability and selection** | Include/exclude repository-relative paths; optional always-run/default selection policy. Shared changes can select multiple steps. |
| **Failure and prerequisites** | Stop or continue, and any essential prerequisite relation. No general dependency scheduler required in V1. |
| **Inputs and outputs** | External rule/schema references and expected tool result format/path. Resolve run-directory tokens to the allocated fixed-root folder; no results-root field. |
| **Execution limits** | Documented timeout/cancellation behavior and permitted environment settings, without storing secrets. |

## **Example: conceptual YAML, not final syntax**

version: 1  
steps:  
  \- { id: frontend-setup, type: deterministic, command: npm ci,  
      workingDirectory: frontend, onFailure: stop }  
  \- id: frontend-build  
    type: deterministic  
    command: npm run build:Debug  
    workingDirectory: frontend  
    paths: \["frontend/\*\*", "shared/\*\*"\]  
    onFailure: stop  
  \- id: frontend-review  
    type: agentic  
    command: \<configured read-only agent invocation\>  
    rules: rules/frontend.md  
    resultFile: \<run-directory\>/frontend-review.raw.json  
    onFailure: continue

Prefer structured executable/argument fields. Syntax and path tokens are illustrative; no result-root override. Resolve config-relative rule/schema paths separately from worktree-relative command directories; run-owned output tokens resolve outside the worktree.

**07  /  PLANNING**

# **Validate early and select safely**

## **Initial validation is a Core use case**

Validate the entire definition before any configured pipeline step, including unselected steps. Use existing parser/validator functionality for syntax and shape, and Engine policy for semantic relationships. Collect actionable errors with step ID, field and path where possible. Do not wait until step 12 to detect an invalid definition.

* Check schema version, duplicate IDs, invalid types, order/prerequisite references, invalid patterns, incompatible fields, bad paths and required input files. Validate the selected plan again before execution.  
* Check executable availability and working directories when they should already exist. Do not falsely reject inputs intentionally created by a prior setup step. Distinguish runtime-only failures (network, authentication, dependency install) from configuration defects.  
* Do not execute untrusted config implicitly. A pipeline is executable code; require an explicitly selected/trusted definition and document the trust boundary.

## **Worktree and change scope**

The external agent prepares the worktree and fetches required refs. SourceAccess reads local Git state only, using Git commands rather than a custom diff parser. Compare the branch to the merge base of the configured target and HEAD; use machine-readable changed paths, include renames/deletions, and handle local changes explicitly. See “Comparison reference” for the proposed default and override policy \[5, 18\].

Use Microsoft.Extensions.FileSystemGlobbing for matching repository-relative paths \[6\]. Normalize separators and specify case sensitivity. Match in memory against changed paths, not a walk of the entire project. A path pattern is a recommendation, not proof that other components are unaffected.

## **Selection rules**

* Return each step’s recommendation and reason. If a supplied/configured base cannot be resolved, fail early with an actionable error. If neither is supplied, recommend all checks conservatively and report that diff-based selection was not applied.  
* Interactive users may override suggested steps subject to documented project policy. Noninteractive runs use the same recommendations and validation, optionally filtered by verification type.  
* Preparation and prerequisites must be handled consistently when filtering or deselecting steps. Reject impossible selections or include required prerequisites with an explicit explanation. Do not execute a dependent build after failed setup merely because it appears later.  
* If no steps are selected, report a distinct no-checks outcome; do not imply a full verification pass.

Record evaluated commit/base, relevant dirty-worktree context and definition identity. If tracked code or the effective definition changes during a run, flag the evidence as changed/stale or require rerun; do not claim an immutable snapshot unless actually evaluated. Exclude generated artifacts from change selection deliberately, not by hiding genuine source edits.

**08  /  EXECUTION**

# **Command execution and AI reviews**

## **Use the platform for process lifecycle**

Start with System.Diagnostics.Process and ProcessStartInfo, not a custom shell or orchestration package. Use ArgumentList for discrete argument values \[7\], explicit working directory, redirected stdout/stderr, and asynchronous completion. Capture both streams concurrently so full buffers cannot deadlock the child. Use CancellationToken and a configured timeout; cancellation of a wait is not the same as terminating a process.

* Distinguish launch failure, timeout, cancellation, exit code, and invalid/missing expected output. Dispose processes and streams. Request orderly termination where supported, then use Kill(entireProcessTree: true) when appropriate; Microsoft notes parent exit does not prove all descendants exited \[8\]. Test cleanup on supported hosts.  
* Windows command shims such as npm.cmd and shell syntax may require an explicit shell/script launcher. Do not guess by splitting on spaces, or build a general shell parser. Test paths with spaces, argument quoting, and noninteractive behavior.  
* Treat commands as trusted configuration. Keep credentials in the existing tool environment or approved credential mechanisms; never write secrets to pipeline files, logs or findings. Cap live output and retain useful diagnostics.

## **One execution path for deterministic and agentic steps**

A build, test, analyzer or agent reviewer is an external command. ExecutionEngine captures process facts and interprets them against configured result expectations. RunAccess persists observed evidence. Reuse this mechanism instead of branching on language, architecture layer or AI provider.

codex exec \--sandbox read-only \`  
  \--output-schema C:\\Rules\\review-schema.json \`  
  \-o \<run-directory\>\\evidence\\manager.raw.json \`  
  "Review the diff using C:\\Rules\\manager.md. Report findings only."

The example illustrates Codex structured output and read-only invocation \[9\]. The external pipeline supplies the actual command and focused guidance; it must receive the intended worktree/diff context. Each review is independent of the implementing agent’s history. No work-item acceptance checks or automatic fixes in V1. Prefer noninteractive review settings and verify source modifications are not occurring. Arbitrary configured commands are not universally sandboxed by Preflight.

## **Optional red-green regression proof**

Allow a project to configure an isolated regression script or reviewer guidance that proves a test fails against unfixed behavior and passes against the fix. Preflight does not generate worktrees, revert source or implement a regression subsystem. Failure should demonstrate the intended behavior, not a compile error. Mutation testing remains deferred.

**09  /  EVIDENCE**

# **Results, aggregation and failure semantics**

Every run writes canonical JSON automatically, including a normalized record for each executed step. Tool-native output is evidence, not the canonical result. The CLI also produces a styled HTML report for every finalized run, regardless of invocation mode.

\<unique-run-id\>/  
  result.json      \# canonical consolidated JSON  
  report.html      \# CLI-generated human-readable report  
  steps/           \# normalized per-step JSON  
  logs/            \# stdout/stderr and diagnostics  
  evidence/        \# raw tool results and reports

RunAccess owns the fixed per-user root; see the following section. Never consume a prior run’s raw output or overwrite source/configuration. Use System.Text.Json \[10\]. If accepting arbitrary JSON Schema, use a maintained validator; deserialization alone is not general schema validation.

| Result contract concept | Minimum useful content |
| :---- | :---- |
| **Step** | ID, name/type, execution status, verification outcome, duration, exit code if available, reason, evidence links, findings when supplied. |
| **Finding** | Originating step, description; severity, file/line, rule reference and suggested correction when supplied. Optional extra data must not replace the common result envelope. |
| **Run** | Schema/run version, run identity, workspace and comparison, evaluated revision/dirty context, definition identity, selected/not-run steps, timing, outcomes, findings and artifact paths. |

Manager gathers outcomes through the normal execution flow; ExecutionEngine performs deterministic aggregation, and RunAccess writes the final JSON. No AI summarizer is necessary. Keep a common envelope plus documented step-specific payloads/mappings; no universal arbitrary-schema transformation engine in V1.

## **Outcome rules to settle in the contract**

* A command that runs successfully and returns valid findings is not an execution error; a zero exit with missing required findings output is not a clean review.  
* Apply configured stop/continue policy after a classified failure; preserve the failure even if later steps succeed. Distinguish whether findings themselves stop execution. Unexecuted selected steps are not passed.  
* Write the final result for normal completion, detected failure and cooperative cancellation where storage remains writable. A crash or unavailable storage can prevent final output: report this honestly and return a failure status.  
* Return the canonical result and neutral artifact locations to the client. Document exit-code meanings. A clean selected run does not imply unselected checks passed or the PR is approved; report-opening errors must not alter the verification outcome.

**09A  /  EVIDENCE**

# **Fixed per-user result storage and discovery**

RunAccess resolves the user’s local application-data directory using the platform API (e.g. Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)) and allocates %LOCALAPPDATA%\\Preflight\\Runs on Windows. This root is fixed: no CLI flag, pipeline field, environment override or fallback to the current repository.

%LOCALAPPDATA%\\Preflight\\Runs\\  
  SalesCompletion-a82f19\\  
    \<unique-run-id\>\\  
      result.json  
      report.html  
      steps\\  
      logs\\  
      evidence/

Use a stable local repository identity (e.g. canonical Git common directory with a stable key) so linked worktrees share history and unrelated same-name repositories do not collide. Record a globally unique run ID and run metadata. Persist outside worktrees and outside the installed tool directory. Never delete prior runs as part of upgrade or worktree cleanup.

Allocate a new run folder and verify writability before launching commands. Resolve Preflight-owned raw output/log paths against that folder; never create a result file in the worktree. Existing project tools may create normal build/test artifacts; capture relevant copies into evidence and do not confuse stale tool output with this run.

## **Retrieval and boundaries**

RunAccess enumerates durable run metadata and reads records by ID. PipelineManager exposes latest/list/get use cases; the CLI renders locations and opens the report only on request. No database, history daemon or separate service is required. The current repo selects latest/list; outside a repo list all; explicit run ID resolves anywhere. Handle missing or malformed history honestly.

Fixed location is a product decision. Storage naming mechanics, retention policy and query signatures remain implementation details. Do not introduce configurable output roots or automatic destructive cleanup.

**09B  /  CLIENT PRESENTATION**

# **Styled HTML is the default review experience**

Generate report.html from the authoritative RunResult after every finalized CLI execution, interactive or noninteractive. Put the renderer in the CLI/presentation project; Core returns neutral data and allocated artifact locations. A headless Core consumer is not required to produce HTML. Do not introduce React, a hosted service, a reporting engine or another behavioral service.

## **Report content and quality**

* Clear headline outcome, counts, pipeline and repository context, evaluated revision/base/local changes, run ID, start/end and durations.  
* All configured steps and their execution/verification outcomes, skip/not-run reasons, failures, duration, actual log and tool evidence links.  
* Group actionable findings by step and severity; include source path/line, cited rule, description, rationale and recommendation when available. Use collapsible details as useful; no requirement for interactive fix selection.  
* Readable, responsive offline HTML with embedded styles and relative artifact links where possible. Escape all dynamic output, avoid untrusted scripts or remote assets, and do not expose credentials. Retain JSON as canonical.

## **Finalization and opening**

Finish live rendering, finalize JSON/evidence, render HTML, print concise status and absolute paths, then automatically open the report in the default browser for an interactive CLI run. Use the platform’s existing shell/default-app launch behavior; do not block waiting for browser exit. On noninteractive or redirected output, save the same artifacts without opening. No results prompt or detailed findings dump.

Attempt a report for failed and gracefully cancelled runs when final evidence can be written. Opening failure is a presentation warning: print the report path and command, preserving verification outcome. If rendering/storage fails, clearly identify missing artifacts and do not claim report creation. Plan-only or rejected selection does not open a report.

**10  /  CLIENT**

# **CLI is only a presentation client**

Use System.CommandLine for argument parsing, help, validation of command syntax and command dispatch \[11\]; use Spectre.Console for interaction and display. Do not duplicate the parser or write custom terminal UI widgets. CLI handlers should map input to a Core request, call the Manager, and render the returned plan/result or observe notifications. No pipeline-specific decisions live in the CLI.

## **Command interface (illustrative)**

preflight \--help  
preflight docs pipeline  
preflight plan \--config C:\\Pipelines\\Sales.yaml \--base origin/main  
preflight run \--config C:\\Pipelines\\Sales.yaml  
preflight run \--config C:\\Pipelines\\Sales.yaml \--non-interactive  
preflight deterministic \--config C:\\Pipelines\\Sales.yaml  
preflight agentic \--config C:\\Pipelines\\Sales.yaml  
preflight results \--list  
preflight results \--run \<id\> \--open

Default run includes both verification types. Core owns filtering and selection. CLI always generates JSON-backed HTML; noninteractive mode suppresses prompts/browser, not artifacts. Exact names remain illustrative.

## **Presentation-only lifecycle**

| Interaction | What the client does |
| :---- | :---- |
| **Before execution** | Request a plan; display worktree, comparison, recommended steps and reasons; use a multi-selection prompt; pass selected IDs back to Core. Cancel without running if requested. |
| **During execution** | Subscribe to neutral events; display step rows, status text/icons, elapsed time, completed/selected count, per-step timing, progress and relevant output. |
| **After execution** | Print brief outcome and absolute paths/retrieval commands; render and automatically open HTML on interactive completion. No final findings dump, results prompt, remediation or approval. |

Spectre.Console Live Display supports composite renderables; the library warns that live display is not thread-safe or compatible with concurrently running prompts/status/progress displays \[12\]. Finish selection before starting one live renderer. Use a table/panel/progress representation inside one rendering surface; serialize updates. A timer can redraw elapsed time without changing Core’s state. Use readable status text, not color alone.

Noninteractive/redirected output uses simple lines, no cursor movement, prompts or automatic browser launch. An explicit results \--open command can reopen existing reports. Future React host remains separate; no UI details determine Core policy or contracts.

**10A  /  CLIENT**

# **Completion and results command examples**

## **Terminal completion (illustrative)**

Preflight completed with findings.  
Run: 20261209-173000-001  
Results: C:\\Users\\\<user\>\\AppData\\Local\\Preflight\\Runs\\...  
JSON:   \<absolute run directory\>\\result.json  
Report: \<absolute run directory\>\\report.html  
Opening report in your default browser.  
Reopen: preflight results \--open  
History: preflight results \--list  
Specific run: preflight results \--run 20261209-173000-001 \--open

The implementation prints full resolved paths, not ellipses or placeholders. Show a concise status and run ID, not the detailed findings. The browser report is the normal post-run review surface.

## **Results retrieval**

preflight results  
preflight results \--open  
preflight results \--list  
preflight results \--run \<id\>  
preflight results \--run \<id\> \--open

results locates latest run for current repo; \--list lists that repo’s history (or all runs when outside a repository). \--run resolves a specific globally unique ID from any directory. \--open opens that report, without running any checks. Show clear no-history/missing-artifact diagnostics. Keep commands and documentation aligned with actual runtime syntax.

All CLI modes use the same persisted JSON and report. External agents can use the printed absolute JSON path or query run history; no need for machine-specific output configuration.

**11  /  ENGINEERING**

# **Project READMEs and implementation standards**

Each .csproj has its own README.md, including both Interface and Service projects listed together below. Write the README before filling in behavior; review its boundary alongside public contracts. A developer should be able to work against contract tests independently.

## **Required README contents**

* Purpose: one sentence and the volatility this project isolates.  
* Owns / does not own: explicit responsibility boundary, including state and side effects.  
* Contracts: public interfaces, owned resource/activity models, requests, outputs, failure semantics and usage examples.  
* Dependencies: allowed references, libraries, ownership of external resources.  
* Testing: how to verify the contract, relevant acceptance criteria and what is deliberately out of scope.

## **Project-by-project README focus**

| Project (short name) | README focus |
| :---- | :---- |
| **Manager.Pipeline.Interface / Service** | Public use cases, neutral notifications; workflow sequence and collaboration. |
| **Engine.Execution.Interface / Service** | Execution activity contract; validation, planning, command lifecycle, outcomes and aggregation. |
| **Access.Pipeline.Interface / Service** | Definition and rule/schema resources; retrieval, errors and paths. |
| **Access.Run.Interface / Service** | Run evidence, fixed per-user root, isolation, latest/list/get history, storage errors. No rendering. |
| **Access.Source.Interface / Service** | Local source facts; comparison semantics, Git behavior and scope. |
| **Core.Contracts / Composition (if used)** | Ownerless cross-cutting values only; DI registrations, lifetimes and host-independent wiring. |
| **Cli** | Commands, docs, selection, live progress, styled offline report and browser launch; no Core decisions. |
| **Core.UnitTests** | Policy and Manager tests with controlled inputs and dependencies. |
| **Core.IntegrationTests** | Real local resource/process tests, headless and cross-project execution. |
| **Cli.UnitTests** | Input mapping, presentation, cancellation and return-code mapping. |

Use constructor injection and test doubles at service boundaries, not for every internal class. Keep implementations internal where practical. Agree on interfaces and their reusable models first; integration is composition, not reworking service internals. Do not duplicate contract types between projects.

**12  /  ENGINEERING**

# **Prefer .NET capabilities and tested libraries**

Use the following as an implementation shortlist, not a requirement to add every package. Verify compatibility and select supported stable versions at implementation time; avoid duplicating capabilities or adding libraries merely for architectural fashion.

| Concern | Recommended capability / guidance |
| :---- | :---- |
| **Solution and build** | net10.0 SDK-style projects, dotnet new / sln / build / test / publish / pack; Visual Studio solution folders \[3\]. |
| **Composition** | Microsoft.Extensions.DependencyInjection; optional Generic Host if it solves an actual lifecycle need \[4\]. |
| **CLI and presentation** | System.CommandLine \+ Spectre.Console \[11, 12\]. One parser, one renderer. |
| **External commands and files** | System.Diagnostics.Process, System.IO, Task/async/await, CancellationToken, Stopwatch or TimeProvider \[7, 8\]. |
| **Configuration** | System.Text.Json or YamlDotNet (if YAML selected). Existing schema validator if arbitrary schemas are supported; no custom parser. |
| **Path matching** | Microsoft.Extensions.FileSystemGlobbing \[6\]. Use Git’s own command output for change facts \[5\]. |
| **JSON and contracts** | System.Text.Json \[10\]; typed common result envelope. Preserve provider-specific raw evidence. |
| **Logging** | Microsoft.Extensions.Logging if useful; distinguish diagnostic logs from authoritative run results. |
| **Testing** | MSTest is a natural team-aligned candidate; use one supported test runner configuration and standard .NET testing practices \[13\]. |
| **Package management** | Directory.Packages.props / Central Package Management; shared Directory.Build.props, .editorconfig, global.json \[14, 15\]. |

## **Repository-level engineering defaults**

* Enable nullable reference types, standard analyzers and a consistent compiler/code-style policy. Prefer standard library APIs, clear names, straightforward data structures and small methods. Keep analyzer policy explicit; do not suppress failures without justification.  
* Use centrally managed package versions and an approved feed/restore configuration. Pin an agreed SDK policy with global.json; avoid preview packages unless a documented need justifies them.  
* Use PackAsTool and ToolCommandName; package Core assemblies and shipped docs \[16\]. Pack to a private local folder and install/update Preflight user-wide using the .NET SDK. No hosted push; local publish is a debug alternative.

No database, agent SDK, dependency scheduler, service bus, event sourcing, microservices, dynamic plugin discovery, hosted API or frontend framework is necessary to meet the V1 baseline. Introduce one only after an actual requirement demonstrates value.

**13  /  VERIFICATION**

# **Test the contracts and integrated behavior**

Use the acceptance criteria as the authoritative checklist. These are testing and construction guidelines, not a project delivery schedule. Tests should focus on public behavior and independently validate service contracts before integration. Microsoft’s unit testing guidance favors isolated, repeatable, readable tests \[13\].

| Acceptance criteria v0.3 | Implementation verification focus |
| :---- | :---- |
| **AC-01.\*, AC-02.\*** | Installed local-feed CLI, external definitions, multi-project invocation, validation, preparation and stop/continue. |
| **AC-03.\*, AC-04.\*** | Local Git comparison, selection reasons, configured order, prerequisites, launch failures, cancellation, timeouts and failure continuation. |
| **AC-05.\*, AC-06.\*** | One generic execution path; deterministic exit/evidence and independent reporting-only reviewer outcomes; malformed output. |
| **AC-07.\*, AC-08.\*** | Live state; canonical JSON, findings, raw evidence, isolated runs and partial outcomes. |
| **AC-10.\*, AC-11.\*** | Evaluated context, no PR operations, headless run, optional observer, identical outcomes across hosts and distinct projects. |
| **AC-17.\*** | Packaged docs, command reference, pipeline examples, rule guidance, agent skill and troubleshooting. |
| **AC-18.\*, AC-19.\*** | Fixed user storage, default HTML and no noninteractive browser, history commands, offline rendering, local tool install/update and durable evidence. |

## **Tests by boundary**

* Engine unit tests: definition/selection/failure/outcome policies and aggregation with controlled facts. Test actual process lifecycle separately in integration tests, using short commands rather than paid AI calls.  
* Manager unit tests: fake Engine and Access contracts; assert meaningful sequence, selected steps only, stop/continue, notifications, final result and evidence on failure or cancellation. Avoid brittle assertions about incidental internal calls.  
* Access integration tests: real temporary Git repo/worktree, renames/deletions and dirty scope, definition retrieval, paths with spaces, artifact isolation and storage failure. Engine integration tests: stdout/stderr, exit, missing executable, timeout and cleanup.  
* End-to-end tests: run two distinct external definitions using the actual Core composition; exercise a clean worktree with preparation, a failed build, findings, invalid reviewer JSON and a headless run. Verify actual artifacts and exit outcomes.  
* CLI tests: request mapping, event rendering, selection, noninteractive mode, report generation/escaping, opening and retrieval, help and exit mapping. Verify installed tool in real terminals. Automated controlled fixtures do not replace mandatory real manual runs.

Enforce project-reference guardrails. Verify all 149 V1 criteria; AC-12–14 are project-defined examples and AC-15 deferred. Complete the strict real-world manual verification section; automated tests alone are insufficient.

**14  /  ADOPTION**

# **Documentation and real developer workflows**

## **Shipped user documentation**

Ship version-matched Markdown docs and complete examples in the local .NET tool package (and debug publish output). Expose through noninteractive help/docs without source checkout or browser. Include report-first behavior, fixed storage and results commands.

## **Example: one installed tool, two applications**

Set-Location C:\\Worktrees\\Sales  
preflight run \--config C:\\Engineering\\Pipelines\\Sales.yaml

Set-Location C:\\Worktrees\\Inventory  
preflight run \--config C:\\Engineering\\Pipelines\\Inventory.yaml

Use the installed preflight command from each worktree. Project definitions and rules remain external. Nothing in Core knows Sales or Inventory.

## **Example: external agent runs a draft PR check**

\# The external agent has already prepared the worktree and refs.  
Set-Location C:\\Worktrees\\PR-12345  
preflight run \--config C:\\Engineering\\Pipelines\\Sales.yaml \`  
  \--base origin/main \--non-interactive

The agent prepares the correct refs/worktree, invokes installed Preflight and reads the printed absolute JSON path or results query. Noninteractive runs save HTML without launching it. Preflight never fetches a PR, creates a worktree, approves, publishes or merges.

## **Help agents author project pipelines**

Provide a reusable skill template and clear authoring instructions as part of the shipped docs. The external coding agent discovers them through CLI commands and writes project-specific files; Preflight does not need an embedded setup agent.

## **Boundaries and unresolved choices**

Do not implement V2 remediation, provider-selection UI, parallel scheduling, continuous improvement or React. Exact contracts, format/schema and retention policy remain open; fixed result root and report-first UX are approved. Local folder feed only; no hosted publication.

**15  /  ADOPTION**

# **Installed-tool onboarding contract**

Goal: a developer can ask an existing coding agent to configure a real project using source and team rules. The installed tool supplies version-matched guidance without a source checkout.

## **Documentation discoverability**

preflight \--help  
preflight docs  
preflight docs pipeline  
preflight docs examples  
preflight docs rules  
preflight docs skills  
preflight docs results

Proposed topics; actual docs output Markdown/plain text without prompts and gives useful errors for unknown topics. Include docs in the local tool package and debug publish output. Avoid hardcoded NuGet cache paths. CLI owns documentation access, not Core.

## **Contents that must ship with the tool**

* Purpose, scope, commands, exit codes, configuration schema and defaults, path conventions and trusted-command safety.  
* Complete external pipeline examples for different technology stacks; preparation, ordering, selection patterns, failure policies and structured reviewer output.  
* Focused rule-authoring guidance, fixed results location and discovery, HTML/JSON examples, troubleshooting and a reusable SKILL.md template.  
* Agent onboarding: discover docs, inspect actual project scripts and rules, author real external pipeline/skill, validate and execute representative complete workflow.

Acceptance traceability: AC-17.01–17.10, AC-18.\*, AC-19.\*. Verify docs against the actual installed version and behavior.

**15  /  ADOPTION**

# **Agent-assisted pipeline and skill authoring**

## **Developer prompt**

“Set up a Preflight pipeline for my current application using the rules in C:\\Engineering\\Standards. Use the installed tool’s help and docs to determine supported configuration, create focused reviewer rules, validate the plan, and create a skill that can prepare a draft PR worktree and invoke Preflight.”

## **Expected external agent workflow**

* Run the help/docs commands. Inspect the actual application, existing package scripts, build/test commands, project boundaries and rule documents. Do not invent commands, paths or unsupported schema fields.  
* Create an external project definition, targeted rule files and result schemas in the agreed location. Include preparation commands, path recommendations, stop/continue policy and read-only independent reviews.  
* Use installed plan/validation; resolve diagnostics. Execute and verify the real pipeline with the developer’s workflow before recommending adoption. Do not substitute a toy command or trivial review.  
* Create or adapt a reusable external agent skill using the agent’s own supported skill mechanism. Codex supports repository and user skill folders and a skill creator \[19\]. Example: .agents/skills/inventory-preflight/SKILL.md.

## **Skill template responsibilities**

Resolve the intended project and pipeline; use the agent’s existing authorized PR/Git tools to obtain source/target refs, fetch them and create an isolated worktree. Invoke Preflight in that worktree with the correct local comparison reference and noninteractive mode. Read the final JSON path and summarize outcomes, skipped steps, evidence and findings. Never silently approve, publish or fix code.

Set-Location C:\\Worktrees\\PR-12345  
preflight run \--config C:\\Engineering\\Pipelines\\Inventory.yaml \`  
  \--base origin/develop \--non-interactive  
preflight results  \# locate the latest run if needed

Preflight ships generic documentation and a skill template; the developer’s agent authoring process creates the actual project-specific skill. Do not silently install skills or write into agent configuration directories. Do not add PR lookup, worktree management, AI onboarding or skill-generation orchestration to Core.

**16  /  PLANNING**

# **Comparison reference: what \--base means**

The comparison reference defines the baseline used to identify changed source paths and recommend checks. It is not a PR ID, branch to check out, or instruction to fetch. The caller prepares the correct local refs and worktree. For draft PRs the agent supplies the actual target branch, not an assumed main branch.

## **Example scenario**

A \--- B \--- C \--- D    origin/main  
       \\  
        E \--- F \--- G  HEAD (prepared worktree)

git diff \--name-status \-z origin/main...HEAD

For a clean worktree, compare merge base B to HEAD G, not main tip D to G. This excludes unrelated changes made on the target since the branch diverged \[5\]. SourceAccess obtains the Git facts; ExecutionEngine matches configured paths. A shared path may recommend multiple layers.

## **Proposed defaults and overrides**

comparison:  
  base: origin/main

preflight run \--config Inventory.yaml  
preflight run \--config Inventory.yaml \--base origin/develop

* Explicit local reference overrides the external configuration default. If neither is set, recommend all checks conservatively; show why diff-based selection was not applied. Invalid explicit or configured refs block before execution.  
* Document dirty-worktree behavior: recommend based on the tracked changes from the resolved merge base to the working tree, plus nonignored untracked paths (Git ls-files \--others \--exclude-standard \[18\]); account for rename/delete paths. If scope cannot be reliably determined, do not silently skip checks.  
* Record resolved worktree, HEAD, base name and commit, merge base, local changes and effective definition identity in plan/results. The comparison selects scope; commands still execute in the current worktree. A changed source state invalidates earlier evidence.

Flags and schema are illustrative. No Git fetch, checkout, merge, PR API or worktree creation inside Preflight. AC-03.\*, AC-10.05–10.06.

**17  /  MANDATORY MANUAL VERIFICATION**

# **Install and upgrade through a private local feed**

Use the .NET 10 SDK’s standard tool packaging and installation commands \[16, 22, 24\]. A private local folder is the feed; no account, sign-in, API key or hosted feed is necessary. The user has explicitly approved installation of Preflight itself as a user-wide tool. Do not install other global tools or package managers, modify PATH manually, publish to hosted feeds or push repository changes.

## **Package and install locally**

\$feed \= "\$env:LOCALAPPDATA\\Preflight\\Packages"  
\# From the Preflight source directory (actual CLI project path):  
dotnet pack \<CLI-project\> \-c Release \-o \$feed \`  
  \-p:PackageVersion=1.0.0  
dotnet tool install \--global Preflight.Cli \`  
  \--source \$feed \--version 1.0.0  
preflight \--version  
preflight \--help

Use the actual package ID, command, paths and versions. Set PackAsTool and ToolCommandName=preflight. Pack the CLI with required Core assemblies and docs. The explicit source restricts tool acquisition to the trusted local feed. Ordinary package restores during build may use existing approved sources; no new authentication should be required for installing the local package.

## **Update and debug**

dotnet pack \<CLI-project\> \-c Release \-o \$feed \`  
  \-p:PackageVersion=1.0.1  
dotnet tool update \--global Preflight.Cli \`  
  \--source \$feed \--version 1.0.1  
preflight \--version

Use a new version for changed packages; do not reuse a cached package version. A small local pack/update script is acceptable. Verify the real user-wide command from other worktrees, not just a DLL path. dotnet publish remains available for debugging, but is not sufficient for final verification. Record installed version and package evidence.

**17  /  MANDATORY MANUAL VERIFICATION**

# **Completion gate: realistic verification, no shortcuts**

IMPLEMENTATION IS NOT COMPLETE until every mandatory scenario and every applicable V1 acceptance criterion is verified with actual evidence.

The implementor must build, install and exercise the working tool as a developer would actually use it. Earlier instructions to keep the manual pipeline small, avoid full builds/test suites, use trivial agent prompts or minimize verification time are superseded. Verification quality and real coverage take priority over convenience or speed.

## **Required real-world verification environment**

Use an authorized existing application, preferably a real multi-layer frontend/backend project, or choose substantive existing public Git repositories with real source, actual build/test commands, useful architecture/quality conventions, and realistic change history. Clone public projects into the developer’s existing local repos directory and prepare local worktrees. Pin revisions and document prerequisites. Choose npm-native frontend dependencies and .NET backend tooling; no pnpm, Yarn or other global installs.

Create a real mixed verification pipeline that a team could adopt, plus a different pipeline for a second real application. Run the actual applicable project builds, meaningful test suites, type checks/lint/analyzers and independent code-quality reviewers. If a project lacks a required kind of check, use a second substantive repository that has it. Targeted tests can demonstrate a particular regression, but may not replace the applicable real verification suite merely to save time.

Author meaningful, separate rule files from actual project standards; include correctness, simplification, test quality and relevant architecture/layer reviews. Real reviewers must independently inspect real diffs without being told the expected finding. Seed realistic bad changes and corrected cases; record findings and compare against known behavior.

A tiny repo, one-line synthetic build, fake successful JSON, simple “answer yes” prompt, or command that only sleeps/prints does not satisfy real-world verification. Controlled commands are supplementary for error/timing cases. Do not silently skip tests or reviewers because they are slow.

**17  /  MANDATORY MANUAL VERIFICATION**

# **Required pipeline deliverables and evidence**

## **Production-quality example pipeline**

Retain a reusable external pipeline definition, rule files, output schemas, reusable invocation skill, setup instructions and source/revision details. Use this as a real quality pipeline, not a disposable demonstration. Include applicable stages such as:

Preparation: npm install / npm ci, dotnet restore  
Deterministic: actual frontend/backend builds and tests  
Analysis: project lint, type checking, static analysis  
Agentic: separate applicable architecture/layer reviews  
Agentic: correctness, simplification, test-quality reviews  
Evidence: per-step JSON, logs, raw results and final report

Configure repository-relative selection, shared dependency scope, prerequisite ordering, meaningful stop/continue policies and distinct reviewer rules. Use the same generic engine for every check. No project logic may be added to Core just to satisfy a fixture.

## **Manual scenario evidence is required**

Record the real command and installed version; repository/commit, branch/base and dirty diff; pipeline and rules; expected behavior before execution; observed output and status; absolute result.json/report.html paths, individual logs and review findings; actual elapsed time; screenshots or terminal transcript when UI behavior matters. Retain evidence paths and corrections/reruns. Use a separate verification record for every scenario, linked to individual AC IDs.

All mandatory scenarios must be run and pass. Expected failures count only when the actual application detects the seeded problem and reports the expected outcome. A blocked dependency/authentication or missing verification capability remains a blocker. Fix product and usability defects, rerun the scenario, and recheck affected criteria. Do not mark an AC passed based on source inspection alone.

Use automated tests as complementary evidence, not a replacement. No V2 remediation, parallelism, React or publication feature is required. Keep test edits local; no upstream changes, hosted package uploads or secret disclosure.

**17  /  MANDATORY MANUAL VERIFICATION**

# **Scenarios 01–03: execute and record**

## **☐ MV-01 — Installed tool and help**

AC-01.\*, AC-17.\*, AC-19.01–19.02

Pack and install from the private local feed. Invoke preflight from unrelated directories and actual target worktrees; verify \--version, \--help and all docs topics, including pipeline, rules, skills, results and troubleshooting. Verify package contents and no feed authentication prompt. Do not use an executable path for these tests.

## **☐ MV-02 — First-time external-agent onboarding**

AC-02.\*, AC-17.\*

Ask an independent local agent to set up a pipeline for the actual project using only installed docs and existing project standards. Inspect the resulting substantive configuration, focused rules and reusable skill. Validate and execute it; fix incomplete or invented documentation/examples. Retain the authored artifacts and agent transcript.

## **☐ MV-03 — Fresh worktree preparation**

AC-01.02, AC-02.07–02.08, AC-02.13, AC-04.\*, AC-05.\*

Prepare a genuinely fresh worktree without local dependencies/build outputs. Run the actual configured npm restore/setup and .NET restore as applicable. Observe setup preceding dependent real builds/tests, correct working directories, evidence and success. Verify failed preparation blocks dependent checks; do not preinstall dependencies to bypass the setup scenario.

**17  /  MANDATORY MANUAL VERIFICATION**

# **Scenarios 04–06: execute and record**

## **☐ MV-04 — Complete clean mixed pipeline**

AC-01.04, AC-04.\*, AC-05.\*, AC-06.\*, AC-08.\*

Run the complete relevant configured pipeline on known-correct code. Execute real applicable frontend/backend builds, tests, analysis commands and multiple independent quality reviews. Verify actual passing results, focused reviewer evidence, canonical JSON and styled HTML. Inspect false positives rather than accepting fabricated clean results.

## **☐ MV-05 — Real Git changes and applicability**

AC-03.\*, AC-10.05–10.06

Use actual frontend-only, backend-only, shared-contract/dependency and documentation changes. Verify expected recommendations against local Git, including default/override base, unrelated target-branch commits, rename/delete, tracked and untracked edits, invalid ref and no default. For shared changes use real shared files; do not fabricate dummy directories. Compare plan and actual runs.

## **☐ MV-06 — Plan and interactive selection**

AC-01.07, AC-03.\*, AC-04.\*, AC-07.01

Run plan without executing any configured command. Confirm real change-based preselection; manually include a nonrecommended check and exclude an optional one. Verify reasons/counts, selected order, prerequisites and a cancelled selection. Exercise no checks selected and invalid prerequisite selection. Compare noninteractive recommendations with the same plan.

**17  /  MANDATORY MANUAL VERIFICATION**

# **Scenarios 07–09: execute and record**

## **☐ MV-07 — Independent execution modes**

AC-01.05–01.06, AC-04.\*, AC-05.\*, AC-06.\*

Execute deterministic-only and agentic-only modes against the real pipeline. Verify configured preparation/prerequisite behavior, no excluded reviews or tests executed, clear skipped statuses, report and JSON for both. Confirm full mixed execution remains the default.

## **☐ MV-08 — Real compilation failure and fail-fast**

AC-02.14, AC-04.\*, AC-05.\*, AC-08.\*

Introduce a real compiler/build failure in the target project. Configure its step to stop. Run and observe actual failure evidence, later steps not run, correct process exit/outcome and report opening. Correct the build and rerun. A synthetic exit 1 alone is insufficient for this scenario.

## **☐ MV-09 — Real functional regression and continuation**

AC-02.14, AC-04.\*, AC-05.\*, AC-08.\*

Introduce a plausible regression in existing behavior that real tests detect. Configure continue-on-failure and verify actual failing assertion and independent subsequent reviews. Fix the regression and rerun; demonstrate project-owned red-green proof if configured. Keep failure reasons, not merely exit codes. Prerequisite-dependent steps still cannot run when prerequisite fails.

**17  /  MANDATORY MANUAL VERIFICATION**

# **Scenarios 10–12: execute and record**

## **☐ MV-10 — Real coding-standard and layer violations**

AC-06.\*, AC-08.\*, AC-12–14 examples

Introduce realistic changes violating actual project rule files across applicable layers. Run separately focused read-only reviewers with diff and rules, not prewritten conclusions. Confirm actionable findings cite the violated rule and source, and unrelated reviewers do not simply duplicate an expected answer. Check no review modifies source.

## **☐ MV-11 — Real simplification review**

AC-06.\*, AC-08.\*, AC-13 examples

Create an otherwise correct change with unnecessary abstraction, duplication or redundant defensive logic. Verify real tests still pass and the independent simplification reviewer identifies a meaningful simpler alternative. Apply the correction outside Preflight and confirm the finding no longer appears on rerun.

## **☐ MV-12 — Real test-quality review**

AC-06.\*, AC-08.\*, AC-12–13 examples

Create a plausible weak test (e.g., misses a boundary, weakens an assertion or mocks away the behavior). Execute the actual test suite and a focused test-quality reviewer. Confirm the reviewer identifies the weakness using actual test/source context. Correct the test and verify improved behavior and review evidence.

**17  /  MANDATORY MANUAL VERIFICATION**

# **Scenarios 13–15: execute and record**

## **☐ MV-13 — Correctness and multiple findings**

AC-06.\*, AC-08.02–08.14, AC-10.\*, AC-12–14 examples

Use a real diff containing independent correctness and quality problems; include relevant security/reliability review if the project supports it. Run distinct reviewers; verify meaningful findings from multiple checks, accurate aggregation, severity and source/rule links, and distinction between successful execution with findings and execution error. No mocked successful reviewer output.

## **☐ MV-14 — Invalid configuration rejected before execution**

AC-02.12, AC-04.07, AC-02.\*

Modify the real definition with a valid setup followed by invalid late or unselected steps. Exercise malformed syntax, duplicate IDs, unsupported fields/types, invalid prerequisite/pattern, missing rules/schema, invalid directories and detectable unavailable executables. Verify actionable diagnostics before the first configured command (use logs/marker evidence). Repair the config and run it.

## **☐ MV-15 — Runtime failure and invalid review outputs**

AC-04.07–04.15, AC-06.12, AC-08.10–08.16

Use controlled cases for unavailable executable, unsuccessful reviewer invocation, missing required result, malformed JSON and invalid schema. Verify no false passes and accurate stop/continue classifications. Retain raw diagnostics, normalized step result, final JSON and HTML. Confirm successful rerun cannot reuse stale output. These fault fixtures supplement actual reviewer runs.

**17  /  MANDATORY MANUAL VERIFICATION**

# **Scenarios 16–18: execute and record**

## **☐ MV-16 — Timeout, cancellation and process cleanup**

AC-04.\*, AC-08.\*, AC-18.05–18.08

Exercise a real subprocess exceeding its configured timeout and cancel a running process with Ctrl+C. Verify child cleanup on supported host, actual statuses, subsequent-step handling, partial evidence, final status and saved report when feasible. Controlled delays and stdout/stderr are appropriate here. Ensure noninteractive execution never blocks for input.

## **☐ MV-17 — Live developer experience**

AC-07.\*, AC-04.\*, AC-18.07

Observe the real mixed pipeline in an actual interactive terminal: step selection, status icons/text/colors, actual completed/selected count, progress, elapsed/per-step times, output while steps run, finding counts, skip reasons and transitions. No fictitious progress. Record screenshots/transcript; verify display remains readable after a genuine failure and while a longer actual check runs.

## **☐ MV-18 — Fixed storage and artifact isolation**

AC-08.\*, AC-10.05–10.06, AC-18.01–18.04

Inspect the real fixed per-user folder after multiple runs and two worktrees. Confirm unique directories, correct repository identity and that all Preflight-generated JSON, logs, evidence and reports stay outside source and tool install paths. Check repository status before/after excluding ordinary project build outputs. Exercise unwritable storage with safe controlled permissions and verify early explicit failure; never claim a written result that is missing.

**17  /  MANDATORY MANUAL VERIFICATION**

# **Scenarios 19–21: execute and record**

## **☐ MV-19 — Default report and terminal handoff**

AC-10.\*, AC-18.05–18.12

Run clean and findings/failure cases interactively. Verify report.html opens automatically in the actual default browser and terminal only shows concise status, full paths and discovery commands. Visually inspect report layout, readable statuses, grouped actionable findings, code context, all step details and functioning log/evidence links. Open offline and test escaping using literal markup in logs. Verify browser-open failure preserves results; noninteractive saves the same artifacts without launching.

## **☐ MV-20 — Retrieve history after worktree removal**

AC-18.02–18.04, AC-18.13–18.16

Run the real pipeline twice from linked worktrees and once in an unrelated repository with the same basename. Verify latest and list resolve the intended repo; exact run ID resolves globally. Remove a disposable evaluated worktree with normal Git tooling, then locate and reopen its historical HTML/JSON/logs from the original repo and unrelated directory. Confirm no execution occurs; test no history and missing ID diagnostics.

## **☐ MV-21 — Agent-driven draft PR workflow**

AC-01.02, AC-01.08–01.10, AC-10.\*, AC-17.\*, AC-18.08

Use the actual reusable skill with an external agent: prepare a representative draft PR worktree using authorized local refs (or a real draft PR where authorized); select correct external configuration, run installed preflight noninteractively, then read the printed JSON location or query exact run. Verify no prompts/browser/PR operations or automated fixes; agent summarizes actual results, not assumed success.

**17  /  MANDATORY MANUAL VERIFICATION**

# **Scenarios 22–24: execute and record**

## **☐ MV-22 — Change rules, fix and rerun**

AC-02.03, AC-05.08, AC-06.07–06.10, AC-08.16, AC-10.07

Change a meaningful external rule, add a real configured check, and rerun without rebuilding Preflight. Verify revised scope/rules and expected outcomes; fix seeded source/test issues outside the tool and rerun actual relevant checks. Confirm unique new results and previous history remain intact. Compare changed definition/code identity and actual findings.

## **☐ MV-23 — Second real application and headless Core**

AC-01.11, AC-02.01–02.03, AC-10.\*, AC-11.\*

Use the same installed command on a substantively different real project with its own setup, real build/tests and focused reviews. Invoke the same Core pipeline through a minimal host/test with no CLI or subscriber; observe equivalent outcomes, canonical artifacts and no prompts/browser. Attach a neutral subscriber and verify live output. Review contracts, READMEs and dependencies; no UI leakage or project-specific logic.

## **☐ MV-24 — Tool upgrade and preserved history**

AC-01.03, AC-17.\*, AC-18.02, AC-19.\*

Pack a new version into the private local folder feed and update user-wide with standard dotnet tool update. Verify preflight \--version and docs match, prior external configuration and reports remain usable, and a new real pipeline run succeeds. Compare old/new evidence; do not reinstall from a hosted feed, overwrite cached package versions or discard history.

**17  /  MANDATORY MANUAL VERIFICATION**

# **Acceptance evidence and completion sign-off**

Use the scenario-to-AC references above as a starting map, not a substitute for individual traceability. Map every one of the 149 active V1 IDs in Acceptance Criteria v0.3 to observed evidence. If a listed scenario does not fully cover an AC, add an actual targeted manual check. AC-12–14 describe project-defined examples; use representative real configured checks. AC-15 is deferred.

## **Evidence record (one per scenario; attach per-AC proof)**

Scenario: MV-\_\_     AC IDs: \_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_  
Installed version / package / commit: \_\_\_\_\_\_\_\_  
Repository / worktree / revisions: \_\_\_\_\_\_\_\_\_\_\_  
Pipeline definition / rules / diff: \_\_\_\_\_\_\_\_\_\_  
Actual commands and expected outcomes: \_\_\_\_\_\_\_  
Observed outcomes and durations: \_\_\_\_\_\_\_\_\_\_\_\_\_  
JSON / HTML / logs / screenshots: \_\_\_\_\_\_\_\_\_\_\_\_  
Status: Passed / Failed / Blocked  
Defect, correction and rerun evidence: \_\_\_\_\_\_\_

## **Mandatory sign-off**

☐ Every MV-01–MV-24 scenario was actually executed and passed with concrete evidence; all 149 V1 criteria are individually verified. No unresolved failures or blockers.

☐ Real reusable production-quality pipelines, substantive code changes, actual builds/tests/analyses and independent reviewers verified. No token demonstration or fake successful result substitutes for actual execution.

☐ Installed command, local-feed upgrade, fixed-root JSON/logs, automatic HTML and history discovery verified. Report visually inspected; no source pollution or browser launches in noninteractive mode.

☐ Automated tests pass; Core independence, Interface project model ownership, README boundaries and dependency rules reviewed. All docs/examples match the installed implementation.

☐ No external package publication, unauthorized source pushes, additional global tools or manual PATH changes. Retain reusable pipeline definitions, rules, skill and full evidence.

Implementor: \_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_   Date: \_\_\_\_\_\_\_\_\_\_\_\_\_\_  
Evidence location: \_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_  
This is the implementor’s release gate, not an in-app approval feature.

**18  /  REFERENCES**

# **Research and decision status**

Sources inform the recommendations; the service layout and implementation choices are proposed for this specific application, not a claim that Microsoft mandates iDesign or that a prototype has been tested.

**\[1\]** [iDesign — Architect’s Master Class; Juval Löwy, Righting Software (Ch. 2–3)](https://idesign.net/Training/Architect-Master-Class) — Volatility-based decomposition and service structure. See also the book: https\://www\.oreilly.com/library/view/righting-software/9780136524007/.

**\[2\]** [Microsoft — Common web application architectures](https://learn.microsoft.com/en-us/dotnet/standard/modern-web-apps-azure-architecture/common-web-application-architectures) — Dependency inversion and layered monolithic deployment; apply the principles to a CLI, not the web-specific structure.

**\[3\]** [Microsoft — dotnet sln](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-sln) — Logical solution folders and .NET 10 SLNX default.

**\[4\]** [Microsoft — Dependency injection guidelines](https://learn.microsoft.com/en-us/dotnet/core/extensions/dependency-injection-guidelines) — Constructor injection, lifetimes and disposal.

**\[5\]** [Git — git diff documentation](https://git-scm.com/docs/git-diff) — Local comparisons and machine-readable changed-path output.

**\[6\]** [Microsoft — File globbing](https://learn.microsoft.com/en-us/dotnet/core/extensions/file-globbing) — Include/exclude patterns and matching path lists.

**\[7\]** [Microsoft — ProcessStartInfo.ArgumentList](https://learn.microsoft.com/en-us/dotnet/api/system.diagnostics.processstartinfo.argumentlist?view=net-10.0) — Structured command arguments.

**\[8\]** [Microsoft — Process.Kill](https://learn.microsoft.com/en-us/dotnet/api/system.diagnostics.process.kill?view=net-10.0) — Termination and descendant-process limitations.

**\[9\]** [OpenAI — Build Code Review with the Codex SDK](https://developers.openai.com/cookbook/examples/codex/build_code_review_with_codex_sdk) — CLI structured-output/read-only example.

**\[10\]** [Microsoft — Deserialize JSON in C\#](https://learn.microsoft.com/en-us/dotnet/standard/serialization/system-text-json/deserialization) — Typed and DOM JSON parsing.

**\[11\]** [Microsoft — System.CommandLine overview](https://learn.microsoft.com/en-us/dotnet/standard/commandline/) — CLI parsing and help support.

**\[12\]** [Spectre.Console — Live Display](https://spectreconsole.net/console/live/live-display/) — Live renderables and concurrency restrictions.

**\[13\]** [Microsoft — Unit testing best practices](https://learn.microsoft.com/en-us/dotnet/core/testing/unit-testing-best-practices) — Behavior-focused, isolated unit tests.

**\[14\]** [Microsoft — Central Package Management](https://learn.microsoft.com/en-us/nuget/consume-packages/central-package-management) — Centralized NuGet package versions.

**\[15\]** [Microsoft — Customize the build by folder](https://learn.microsoft.com/en-us/visualstudio/msbuild/customize-by-directory) — Directory.Build.props and shared MSBuild defaults.

**\[16\]** [Microsoft — Create a .NET tool](https://learn.microsoft.com/en-us/dotnet/core/tools/global-tools-how-to-create) — Pack and distribute an installable CLI tool.

\[17\] Juval Löwy — Righting Software, Chapter 3, “What’s in a Name”; iDesign: https\://www\.idesign.net/Books/Righting-Software. Naming and activity/resource distinctions.

\[18\] Git — git-ls-files: https\://git-scm.com/docs/git-ls-files; git-diff: https\://git-scm.com/docs/git-diff.html. Local comparison and untracked paths.

\[19\] OpenAI — Build skills: https\://learn.chatgpt.com/docs/build-skills. Skill folders, authoring and discovery.

\[20\] Vitest — Command Line Interface: https\://vitest.dev/guide/cli. Run a selected file in non-watch mode.

**\[21\]** [Microsoft — dotnet publish](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-publish) — Prepare executable deployment files locally; no feed upload.

**\[22\] Microsoft — dotnet tool install: https\://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-tool-install. User-wide tools, local source and exact version.**[Microsoft — dotnet tool install](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-tool-install)

**\[23\] Microsoft — dotnet tool update: https\://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-tool-update. Local tool updates.**[expressjs/serve-static](https://github.com/expressjs/serve-static)

\[24\] Microsoft — Local NuGet feeds: https\://learn.microsoft.com/en-us/nuget/hosting-packages/local-feeds. Folder-based package sources.

\[25\] Microsoft — Environment.SpecialFolder and Environment.GetFolderPath: https\://learn.microsoft.com/en-us/dotnet/api/system.environment.specialfolder. Per-user application data.

## **Document status**

Approved V1: .NET 10 modular monolith, five service pairs and reusable public contracts, independent Core, Spectre.Console live CLI, sequential external pipelines, reporting-only reviews, fixed per-user evidence and default static HTML, history commands, installed documentation and private local folder feed. V0.5 supersedes earlier small-workload verification and local-publish-only restrictions. All 24 mandatory scenarios and 149 V1 criteria require actual evidence. Exact contracts and schema examples remain illustrative; the guide does not claim the application has been verified.