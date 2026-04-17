# CLAUDE.md — Import Service

## Purpose

Administrative data-ingestion service. Accepts structured files (CSV) and drives automated API-based import scripts to seed reference data by calling the authoritative reference-service gRPC commands. This service is the ingestion pipeline described in the cross-service identity-resolution section of the root `CLAUDE.md` — it is how the reference data gets seeded.

Business rules and domain validation are enforced by the target services. ImportService is a translator and orchestrator, not a validator of baseball domain rules. Its job is to extract, resolve conflicts, and faithfully deliver import items to the correct gRPC endpoint in the correct order.

**Import scripts only target the larger domain entities:** `Stadium`, `Team`, `Player`, `ScheduledGame`. Leagues, conferences, and divisions are small enough that CSV upload is sufficient and scripts are not needed.

**Out of scope:** live game data, roster updates, any data that is not reference data.

---

## Architecture

**Clean Architecture + DDD + CQRS**, per repo conventions. Dependency rule and layer structure follow `PlayerService`, with two intentional deviations.

### Deviation 1 — HTTP Minimal API, not gRPC

File upload is the primary CSV intake path. gRPC is unsuitable for multipart file streaming. The Presentation layer uses ASP.NET Core Minimal API endpoints. The in-house CQRS dispatcher, command/query handler pattern, `ErrorOr` returns, and FluentValidation validators are identical to other services — only the transport differs.

### Deviation 2 — No Kafka / outbox

Domain events raised by aggregates are **not** published to Kafka. Import lifecycle events are internal administrative concerns — no downstream service subscribes to them. The outbox infrastructure is omitted entirely. `IDomainEvent` / `OutboxEventTypeAttribute` exist in the Domain layer for consistency, but there is no outbox table, no poller, and no `Baseball.Messaging` reference.

**Stack:** .NET 10, PostgreSQL via EF Core 10 (Npgsql), `ErrorOr`, `FluentValidation`, Serilog, `System.Threading.Channels`, `Microsoft.Extensions.Http.Resilience` (Polly). In-house CQRS dispatcher (no MediatR). gRPC client packages from `Baseball.Contracts.*` referenced only in Infrastructure.

**Outbound gRPC endpoints** — configured under `ServiceEndpoints` in `appsettings.json`:

| Service | gRPC address |
|---|---|
| LeagueService | `http://localhost:5100` |
| PlayerService | `http://localhost:5200` |
| TeamService | `http://localhost:5300` |
| StadiumService | `http://localhost:5400` |
| SeasonService | `http://localhost:5500` |

ImportService has **no gRPC listener** — HTTP/1.1 only. No Kestrel endpoint configuration required.

---

## Core Design: The ETL Pipeline

Every import operation — whether sourced from a CSV file or an external API — is modelled as three phases: **Extract → Resolve → Load**. These phases are explicit, independently testable, and reused by both the CSV polling worker and the script runner.

```
Extract   → IAsyncEnumerable<TDto>         source-specific; CSV or API
Resolve   → ResolvedAction                 conflict-check + intent construction; no writes
Load      → ImportResult                   execute the pre-resolved action; writes only
```

Separating Resolve from Load enables `AllOrNothing`: run the Resolve phase for every row first, check for any `FailAction`, then commit to loading only if the plan is clean. Neither phase duplicates the other's logic.

### Phase 1 — Extract

**For CSV imports:** `ICsvParser<TDto>` (described below). Returns `IEnumerable<TDto>` synchronously; wrapped into an async enumerable at the handler level.

**For script imports:** `IApiExtractor<TDto>` (described in the Scripts section). Returns `IAsyncEnumerable<TDto>`; pages through external API responses.

The two extraction abstractions are kept separate because their setup, configuration, and error surfaces are different. What is unified is everything downstream: both produce the same `TDto` neutral records fed into the shared pipeline.

### Phase 2 — Resolve (`IImportPipeline<TDto>`)

```csharp
public interface IImportPipeline<TDto>
{
    EntityType EntityType { get; }

    /// Conflict-check + command construction. No writes.
    /// Called for every item before any LoadAsync call (AllOrNothing),
    /// or immediately before each LoadAsync (normal mode).
    Task<ResolvedAction> ResolveAsync(TDto row, ConflictMode mode, CancellationToken ct);

    /// Execute the action produced by ResolveAsync. Writes only.
    Task<ImportResult> LoadAsync(ResolvedAction action, CancellationToken ct);
}
```

`ResolveAsync` does the following in sequence:
1. Extract the external ID from the DTO (each pipeline knows its identity field).
2. Depending on `ConflictMode`, call or skip `GetBy<ExternalId>` on the target service.
3. Based on mode + existence result, produce a `ResolvedAction`.

`LoadAsync` does not re-examine existence. It executes exactly what `ResolveAsync` decided.

### `ResolvedAction`

The intermediate value connecting the Resolve and Load phases. Carries both the decision and all data needed to execute it — so the Load phase makes no independent decisions.

```csharp
public abstract record ResolvedAction(EntityType EntityType);

// Issue a create command to the target service
public record CreateAction(EntityType EntityType, object Command) : ResolvedAction(EntityType);

// Issue an update command to the target service (requires existing entity ID)
public record UpdateAction(EntityType EntityType, object Command) : ResolvedAction(EntityType);

// Entity already exists; no write needed. Counts as succeeded.
public record SkipAction(EntityType EntityType, string Reason) : ResolvedAction(EntityType);

// This item cannot be imported. Counts as failed.
public record FailAction(EntityType EntityType, string Reason) : ResolvedAction(EntityType);
```

`Command` is `object` on the base type to allow runtime dispatch through `IImportPipelineDispatcher` without exposing generic type parameters at the dispatcher boundary. Each `IImportPipeline<TDto>` implementation casts internally to its known command type.

### Phase 3 — Load (via `IImportPipelineDispatcher`)

The polling worker and script runner operate on rows that have lost their compile-time DTO type. The dispatcher restores it:

```csharp
public interface IImportPipelineDispatcher
{
    /// Deserializes row.RawPayload to the correct TDto, then delegates to
    /// the registered IImportPipeline<TDto>.ResolveAsync.
    Task<ResolvedAction> ResolveAsync(ImportRow row, ConflictMode mode, CancellationToken ct);

    /// Delegates to the registered IImportPipeline<TDto>.LoadAsync.
    /// The action must have been produced by the ResolveAsync above.
    Task<ImportResult> LoadAsync(ResolvedAction action, CancellationToken ct);
}
```

The Infrastructure implementation maintains a `Dictionary<EntityType, IPipelineEntry>` populated by DI registration. `IPipelineEntry` is an internal non-generic wrapper that holds the typed pipeline + the DTO deserializer for that entity type.

---

## Conflict and Failure Modes

Both `ImportJob` (CSV) and `ImportScriptRun` (scripts) carry these modes as configuration set at invocation time.

### `ConflictMode` enum

| Value | Resolve behaviour |
|---|---|
| `Blind` | Skip the `GetByExternalId` call entirely. Issue the create command directly. Target service's own idempotency is the only safety net. Best for first-seed runs — zero extra round-trips. |
| `SkipExisting` | Call `GetByExternalId`. If found → `SkipAction`. If not found → `CreateAction`. *Default.* |
| `UpdateExisting` | Call `GetByExternalId`. If found → `UpdateAction`. If not found → `CreateAction`. Only valid for entity types whose pipeline implements an update path; otherwise falls back to `SkipExisting` and logs a warning. |
| `FailOnConflict` | Call `GetByExternalId`. If found → `FailAction("Conflict: entity already exists")`. If not found → `CreateAction`. Forces manual review of any duplicate before proceeding. |

### `FailureMode` enum

| Value | Behaviour |
|---|---|
| `ContinueOnError` | Failed items are recorded; execution continues to the next item. The job/run completes with `Status = Completed` even if `FailedItems > 0`. *Default.* |
| `StopOnFirstFailure` | Any item failure immediately halts processing. Remaining items are left `Pending`. Job/run transitions to `Failed`. |

### `AllOrNothing` (bool, on `ImportJob` only)

When `true`, the worker runs a **full Resolve pass before any Load call**. If any row produces a `FailAction`, the entire job is aborted before any writes occur. See worker flow below.

`AllOrNothing` is a CSV-only concept. Script runs use `FailureMode` for equivalent control.

---

## Domain Model

### Aggregate: `ImportJob`

Tracks a single batch CSV import. Separate from `ImportRow` for three reasons: (1) the worker queries rows directly by priority and status — a cross-aggregate query; (2) each row has its own lifecycle; (3) eager-loading thousands of rows onto the job would be prohibitive.

```
ImportJob (AggregateRoot<ImportJobId>)
├── FileName          (string)
├── EntityType        (EntityType enum)
├── Source            (ImportSource enum)
├── ConflictMode      (ConflictMode enum)
├── FailureMode       (FailureMode enum)
├── AllOrNothing      (bool)
├── Status            (ImportJobStatus enum)
├── TotalRows         (int)
├── SucceededRows     (int)
├── FailedRows        (int)
├── CreatedAt         (DateTimeOffset)
└── CompletedAt       (DateTimeOffset?)
```

**`ImportJobStatus` enum:** `Pending`, `Resolving`, `ResolutionFailed`, `Processing`, `Completed`, `Failed`.

- `Resolving` — only when `AllOrNothing = true`; the worker is running the Resolve pass.
- `ResolutionFailed` — terminal; at least one row resolved to `FailAction` before any writes.
- `Failed` — terminal; processing complete but at least one row failed to load.

**Factory:** `ImportJob.Create(fileName, entityType, source, totalRows, conflictMode, failureMode, allOrNothing)`.

**Mutating methods:**

| Method | Notes |
|---|---|
| `MarkResolving()` | `Pending → Resolving`. Only when `AllOrNothing = true`. |
| `MarkResolutionFailed()` | `Resolving → ResolutionFailed`. Terminal. Raises `ImportJobResolutionFailed`. |
| `MarkProcessing()` | `Pending → Processing` (normal) or `Resolving → Processing` (post-clean-resolution). |
| `RecordRowOutcome(succeeded: bool)` | Increments counters. Auto-transitions to `Completed` or `Failed` when `SucceededRows + FailedRows == TotalRows`. |

**Invariants:** `TotalRows > 0`. `SucceededRows + FailedRows <= TotalRows`. `MarkResolving()` only valid when `AllOrNothing = true`. Status is one-way except as documented.

---

### Aggregate: `ImportRow`

```
ImportRow (AggregateRoot<ImportRowId>)
├── ImportJobId       (reference — not a navigation property in domain)
├── EntityType        (EntityType enum — denormalized)
├── Source            (ImportSource enum — denormalized)
├── ExternalId        (string — stable key from source system; idempotency key)
├── RawPayload        (string — neutral RowDto serialized as JSON)
├── ResolvedAction    (string? — serialized ResolvedAction JSON; set after Resolve phase)
├── Status            (ImportRowStatus enum)
├── ErrorMessage      (string?)
└── ProcessedAt       (DateTimeOffset?)
```

`ResolvedAction` is persisted on the row after the Resolve phase in `AllOrNothing` mode. The Load phase reads it back rather than re-resolving. In normal mode, resolve and load happen in sequence in the same worker tick and the field remains null.

**`ImportRowStatus` enum:** `Pending`, `Resolving`, `Processing`, `Succeeded`, `Failed`.

**Factory:** `ImportRow.Stage(importJobId, entityType, source, externalId, payload)`.

**Mutating methods:**

| Method | Notes |
|---|---|
| `MarkResolving()` | `Pending → Resolving`. AllOrNothing mode only. |
| `MarkResolved(serializedAction)` | `Resolving → Pending` (re-queued for load). Stores resolved action. |
| `MarkProcessing()` | `Pending → Processing`. |
| `MarkSucceeded(processedAt)` | `Processing → Succeeded`. |
| `MarkFailed(errorMessage, processedAt)` | `Processing → Failed`. |
| `ResetForRetry()` | `Failed → Pending`. Clears error + resolved action. |

**Invariants:** `ExternalId` non-empty. `RawPayload` non-empty valid JSON. `(ImportJobId, ExternalId)` unique within a job.

---

### Aggregate: `ImportScriptRun`

Tracks one invocation of a named import script. Scripts do **not** create `ImportJob`/`ImportRow` records — script runs track their own counters and step results. Per-item row tracking for scripts is a future enhancement.

```
ImportScriptRun (AggregateRoot<ImportScriptRunId>)
├── ScriptId          (string — slug matching IImportScript.Id)
├── ScriptName        (string — denormalized display name)
├── Parameters        (IReadOnlyDictionary<string, string> — serialized to JSONB)
├── Configuration     (ScriptRunConfiguration value object)
│   ├── ConflictMode  (ConflictMode enum)
│   └── FailureMode   (FailureMode enum)
├── Status            (ImportScriptRunStatus enum)
├── TotalItems        (int? — null until first step determines scope)
├── ProcessedItems    (int)
├── SucceededItems    (int)
├── FailedItems       (int)
├── CurrentStepIndex  (int — -1 = not started)
├── StepResults       (IReadOnlyList<StepRunResult> — persisted as JSONB array)
├── ErrorMessage      (string?)
├── CreatedAt         (DateTimeOffset)
├── StartedAt         (DateTimeOffset?)
└── CompletedAt       (DateTimeOffset?)
```

**`ImportScriptRunStatus` enum:** `Pending`, `Running`, `Completed`, `Failed`, `Cancelled`.

**`StepRunResult` value object** (child of the run; no separate table):
```
StepRunResult
├── StepName       (string)
├── StartedAt      (DateTimeOffset)
├── CompletedAt    (DateTimeOffset?)
├── Status         (StepStatus: Running | Completed | Failed | Skipped)
├── ItemsProduced  (int)
├── Succeeded      (int)
├── Failed         (int)
└── ErrorMessage   (string?)
```

**Factory:** `ImportScriptRun.Create(scriptId, scriptName, parameters, configuration)`.

**Mutating methods:**

| Method | Notes |
|---|---|
| `MarkStarted(startedAt)` | `Pending → Running`. |
| `BeginStep(stepIndex, stepName, startedAt)` | Updates `CurrentStepIndex`, appends a running `StepRunResult`. |
| `SetTotalItems(count)` | Called by the first step once item scope is known. May be updated by later steps. |
| `RecordItemOutcome(succeeded: bool)` | Increments `ProcessedItems` + `SucceededItems` or `FailedItems`. |
| `CompleteStep(stepIndex, completedAt, status, errorMessage?)` | Updates the matching `StepRunResult`. |
| `MarkCompleted(completedAt)` | `Running → Completed`. |
| `MarkFailed(errorMessage, completedAt)` | `Running → Failed`. |
| `MarkCancelled(completedAt)` | `Running → Cancelled`. |

---

### `ImportScript` (Non-persisted definition)

The **definition** of a script — its name, description, parameters, and steps. Implemented as C# classes registered in DI, not stored in the database. Adding a new script is a code deployment.

Scripts implement the strongly-typed `IImportScript<TParams>` (not the base `IImportScript` directly). The base interface is used by the runner and registry, which work non-generically.

```csharp
// Non-generic base — used by the runner and registry.
public interface IImportScript
{
    string Id { get; }         // stable slug, e.g. "mlb-stadiums"
    string Name { get; }
    string Description { get; }
    IReadOnlyList<EntityType> EntityTypes { get; }
    IReadOnlyList<ImportSource> SupportedSources { get; }
    IReadOnlyList<ParameterDescriptor> Parameters { get; }
    IReadOnlyList<IScriptStep> BuildSteps(IServiceProvider scope);

    // Default: creates a base ScriptExecutionContext with raw string parameters.
    // Overridden via DIM in IImportScript<TParams> to produce a typed context.
    ScriptExecutionContext CreateContext(
        ImportScriptRunId runId,
        IReadOnlyDictionary<string, string> rawParameters,
        ScriptRunConfiguration configuration,
        ScriptDataBag bag,
        IRunProgressReporter reporter);
}

// Strongly-typed variant. Script classes implement this.
public interface IImportScript<TParams> : IImportScript where TParams : ScriptParameters
{
    // Parse raw string dict → typed record. Called once per run, after validation.
    TParams ParseParameters(IReadOnlyDictionary<string, string> raw);

    // Script implementors declare typed steps here; BuildSteps DIM delegates to this.
    IReadOnlyList<IScriptStep<TParams>> BuildTypedSteps(IServiceProvider scope);

    // DIMs bridge the non-generic interface. Scripts do not override these.
    IReadOnlyList<IScriptStep> IImportScript.BuildSteps(IServiceProvider scope)
        => BuildTypedSteps(scope).Cast<IScriptStep>().ToList();

    ScriptExecutionContext IImportScript.CreateContext(...) =>
        new ScriptExecutionContext<TParams>(runId, ParseParameters(rawParameters), ...);
}
```

`ScriptParameters` — base record all typed parameter records extend:
```csharp
public abstract record ScriptParameters;
```

`ParameterDescriptor` — drives the API contract and `IParameterValidator` (string-level validation before `ParseParameters` is called):
```
ParameterDescriptor
├── Name         (string — e.g. "year")
├── Type         (ParameterType: Integer | String | Date | Boolean)
├── Required     (bool)
├── Description  (string)
└── DefaultValue (string?)
```

---

### Domain Events

| Event | Aggregate | Discriminator |
|---|---|---|
| `ImportJobCreated` | ImportJob | `import.job-created` |
| `ImportJobCompleted` | ImportJob | `import.job-completed` |
| `ImportJobFailed` | ImportJob | `import.job-failed` |
| `ImportJobResolutionFailed` | ImportJob | `import.job-resolution-failed` |
| `ImportRowStaged` | ImportRow | `import.row-staged` |
| `ImportRowSucceeded` | ImportRow | `import.row-succeeded` |
| `ImportRowFailed` | ImportRow | `import.row-failed` |
| `ImportRowRetried` | ImportRow | `import.row-retried` |
| `ImportScriptRunCreated` | ImportScriptRun | `import.script-run-created` |
| `ImportScriptRunStarted` | ImportScriptRun | `import.script-run-started` |
| `ImportScriptRunCompleted` | ImportScriptRun | `import.script-run-completed` |
| `ImportScriptRunFailed` | ImportScriptRun | `import.script-run-failed` |
| `ImportScriptRunCancelled` | ImportScriptRun | `import.script-run-cancelled` |

Events are raised on aggregates but not published to Kafka or written to an outbox.

---

## Import Flow: CSV Uploads

### Commands

| Command | Returns | Notes |
|---|---|---|
| `UploadImportFileCommand(fileName, entityType, source, csvStream, conflictMode, failureMode, allOrNothing)` | `ImportJobId` | Creates `ImportJob`, parses CSV via `ICsvParserFactory`, stages all `ImportRow` aggregates. All in one transaction. `conflictMode` defaults to `SkipExisting`; `failureMode` defaults to `ContinueOnError`; `allOrNothing` defaults to `false`. |
| `RetryFailedRowsCommand(importJobId)` | `Success` | Resets all `Failed` rows to `Pending` via `ResetForRetry()`. Only applicable to jobs in `Failed` status — not `ResolutionFailed`. |

### `AllOrNothing` Worker Flow

```
detect job.AllOrNothing = true AND job.Status = Pending:
  MarkResolving(job)
  for each row in job (all, not batched):
    row.MarkResolving()
    action ← dispatcher.ResolveAsync(row, job.ConflictMode)
    row.MarkResolved(serialize(action))
  save all row state

  if any row has a FailAction:
    for each FailAction row: row.MarkFailed("[Resolution] " + reason, now)
    for each non-FailAction row: leave as Pending (not failed)
    MarkResolutionFailed(job) → terminal; job done

  if all rows resolved cleanly (no FailAction):
    MarkProcessing(job)
    → continue to normal execution phase below
```

In the execution phase, the row already has a serialized `ResolvedAction`. The dispatcher reads it back and calls `LoadAsync` without re-calling `ResolveAsync`.

### Normal Worker Flow (non-AllOrNothing, or post-resolution phase)

```
loop:
  create DI scope
  GetPendingRowsBatchQuery(batchSize)   ← priority-ordered; skips blocked lower-priority rows
  for each row:
    row.MarkProcessing()
    action ← (row.ResolvedAction is set)
                ? deserialize(row.ResolvedAction)
                : await dispatcher.ResolveAsync(row, job.ConflictMode)
    if action is SkipAction:  row.MarkSucceeded(now)        ← idempotent skip
    if action is FailAction:  row.MarkFailed(reason, now)
    if action is Create/Update:
      result ← await dispatcher.LoadAsync(action)
      result.IsSuccess → row.MarkSucceeded(now)
      !result.IsSuccess → row.MarkFailed(result.ErrorMessage, now)
    job.RecordRowOutcome(succeeded)
    if job.FailureMode = StopOnFirstFailure AND !succeeded:
      abort batch; leave remaining rows Pending; MarkFailed(job)
  delay PollingIntervalSeconds
```

---

## Import Flow: Scripts

### `IScriptStep`

The unit of composability within a script. Steps are executed in declared order. The shared `ScriptExecutionContext` passes data between steps.

```csharp
// Non-generic base — used by the runner.
public interface IScriptStep
{
    string Name { get; }
    Task ExecuteAsync(ScriptExecutionContext context, CancellationToken ct);
}

// Strongly-typed variant. Step classes for a script implement this.
// The DIM casts the base context to ScriptExecutionContext<TParams> before delegating.
public interface IScriptStep<TParams> : IScriptStep where TParams : ScriptParameters
{
    Task ExecuteAsync(ScriptExecutionContext<TParams> context, CancellationToken ct);

    Task IScriptStep.ExecuteAsync(ScriptExecutionContext context, CancellationToken ct)
        => ExecuteAsync((ScriptExecutionContext<TParams>)context, ct);
}
```

**`ScriptExecutionContext`:**
```csharp
// Base context — runner holds this type.
public class ScriptExecutionContext
{
    public ImportScriptRunId RunId { get; }
    public IReadOnlyDictionary<string, string> RawParameters { get; } // raw string dict; for logging
    public ScriptRunConfiguration Configuration { get; }
    public ScriptDataBag Bag { get; }          // typed inter-step data store
    public IRunProgressReporter Progress { get; }
}

// Typed context — produced by IImportScript<TParams>.CreateContext; received by IScriptStep<TParams>.
public sealed class ScriptExecutionContext<TParams> : ScriptExecutionContext
    where TParams : ScriptParameters
{
    public TParams Parameters { get; }  // parsed, strongly-typed; no string conversion needed in steps
}
```

**`ScriptDataBag`** — `Dictionary<string, object>` with typed helpers `Set<T>`, `Get<T>`, `TryGet<T>`. Step 1 writes game IDs; step 2 reads them.

**Example multi-step script:**
```
Script: "Import 2024 Scheduled Games + Pitch Data"

Step 1: FetchScheduledGamesStep  (IScriptStep<ImportScheduledGamesParameters>)
  → context.Parameters.Year — int, no parsing needed
  → calls SeasonService (or MLB Stats API)
  → produces List<ScheduledGameRowDto>
  → writes imported game IDs to Bag["game_ids"]

Step 2: FetchPitchDataStep  (IScriptStep<ImportScheduledGamesParameters>)
  → reads Bag["game_ids"]
  → calls PitchData API for each game
  → imports pitch-level records into future PitchService
```

Both steps use the shared `IImportPipeline<TDto>` for conflict resolution and loading. Steps that only fetch data without importing (e.g., a "gather IDs" step) do not use the pipeline.

### `IRunProgressReporter`

```csharp
public interface IRunProgressReporter
{
    ValueTask SetTotalAsync(int total, CancellationToken ct);
    ValueTask RecordItemAsync(bool succeeded, string? errorMessage, CancellationToken ct);
    ValueTask PostMessageAsync(string message, CancellationToken ct);
}
```

Writes to a `Channel<ImportScriptProgressEvent>` consumed by the SSE endpoint. Also calls `run.RecordItemOutcome(succeeded)` and flushes to the database on a configurable flush interval (every N items or M seconds) to avoid per-item DB writes.

### `ImportScriptRunner` (Background Service)

```
loop:
  create DI scope
  GetNextPendingScriptRunQuery → oldest Pending ImportScriptRun
  if none: delay PollingIntervalSeconds; continue

  resolve IImportScript via IImportScriptRegistry
  if not found: MarkFailed("Script not registered")

  validate parameters via IParameterValidator
  if invalid: MarkFailed(validation errors)

  MarkStarted(run)
  register Channel<ImportScriptProgressEvent> in ImportScriptRunChannelRegistry
  context ← script.CreateContext(run.Id, rawParameters, configuration, bag, reporter)
            -- returns ScriptExecutionContext<TParams> for typed scripts

  for each step in script.BuildSteps(scope):
    run.BeginStep(index, step.Name, now)
    await step.ExecuteAsync(context, ct)
    -- IScriptStep<TParams>.ExecuteAsync DIM casts context to ScriptExecutionContext<TParams>

    if context.Configuration.FailureMode = StopOnFirstFailure AND run.FailedItems > 0:
      run.CompleteStep(index, now, Failed)
      run.MarkFailed("StopOnFirstFailure triggered")
      write terminal SSE event; complete channel; break

    run.CompleteStep(index, now, Completed)

  if not already failed: run.MarkCompleted(now)
  write terminal SSE event; complete channel
```

Only one run per script executes at a time. A second invocation of the same script while one is `Running` is queued as `Pending` and picked up after the current run completes.

### SSE Progress Streaming

**Endpoint:** `GET /import/scripts/runs/{runId}/stream`
- `Content-Type: text/event-stream`; `Cache-Control: no-cache`
- No auth required (informational)

**Event types** (JSON payload in the `data:` field):

```
event: progress
data: {"processedItems":42,"totalItems":200,"succeededItems":40,"failedItems":2,"currentStep":"FetchScheduledGamesStep"}

event: step-started
data: {"stepName":"FetchPitchDataStep","stepIndex":1}

event: step-completed
data: {"stepName":"FetchScheduledGamesStep","succeeded":198,"failed":2,"durationMs":4200}

event: message
data: {"text":"Fetching page 3 of 12 from MLB Stats API..."}

event: completed
data: {"status":"Completed","succeededItems":198,"failedItems":2,"durationMs":18000}

event: failed
data: {"errorMessage":"Step 'FetchPitchDataStep' encountered a fatal error: ..."}
```

**Implementation:** `ImportScriptRunChannelRegistry` is a singleton `ConcurrentDictionary<ImportScriptRunId, Channel<ImportScriptProgressEvent>>`. The runner writes events; the endpoint reads via `await foreach`. If the run has already completed when the client connects, the endpoint queries the database and writes a synthetic terminal event immediately. No SignalR. SSE framing is ~10 lines of inline code (`Content-Type: text/event-stream`, `event:/data:` lines, `FlushAsync`).

---

## Parsing Abstraction (CSV)

### CSV parsing library: CsvHelper

All parsers use **CsvHelper**. Standard setup applied consistently:

```csharp
var config = new CsvConfiguration(CultureInfo.InvariantCulture)
{
    HasHeaderRecord = true,
    TrimOptions = TrimOptions.Trim,
    MissingFieldFound = null,
    HeaderValidated = null,
    PrepareHeaderForMatch = args => args.Header.ToLowerInvariant().Replace("_", ""),
};
```

### `ICsvParser<TDto>`

```csharp
public interface ICsvParser<out TDto>
{
    EntityType EntityType { get; }
    ImportSource Source { get; }
    IEnumerable<TDto> Parse(Stream csv);
}
```

Implementations live in `Infrastructure/Parsing/<Source>/`. Each parser owns an inner `ClassMap<TDto>`. CSV parsing errors surface as `CsvHelperException` caught by `UploadImportFileCommandHandler` and converted to `ErrorOr` validation errors with row number and offending field.

### `ICsvParserFactory`

```csharp
public interface ICsvParserFactory
{
    bool TryGetParser(EntityType entityType, ImportSource source, out ICsvParser<object> parser);
}
```

Returns `false` (not throws) when no parser is registered. Returns `false` → `Error.Validation` in the command handler.

---

## Application Abstractions (full list)

```
Application/Abstractions/
├── Messaging/
│   ├── ICommand.cs
│   ├── ICommandHandler.cs
│   ├── IQuery.cs
│   └── IQueryHandler.cs
├── Repositories/
│   ├── IImportJobRepository.cs
│   ├── IImportRowRepository.cs
│   ├── IImportScriptRunRepository.cs
│   └── IUnitOfWork.cs
├── Contexts/
│   ├── IImportDbContext.cs
│   └── IImportDbQueryContext.cs
├── Parsing/
│   ├── ICsvParser.cs
│   └── ICsvParserFactory.cs
├── Pipeline/
│   ├── IImportPipeline.cs            -- the core ETL pipeline interface
│   ├── IImportPipelineDispatcher.cs  -- runtime dispatch by EntityType
│   ├── ResolvedAction.cs             -- CreateAction | UpdateAction | SkipAction | FailAction
│   └── ImportResult.cs               -- { IsSuccess, ErrorMessage? }
└── Scripts/
    ├── IImportScript.cs              -- IImportScript (base) + IImportScript<TParams>
    ├── IImportScriptRegistry.cs
    ├── IScriptStep.cs                -- IScriptStep (base) + IScriptStep<TParams>
    ├── IRunProgressReporter.cs
    ├── IParameterValidator.cs
    ├── ScriptExecutionContext.cs     -- ScriptExecutionContext (base) + ScriptExecutionContext<TParams>
    ├── ScriptParameters.cs           -- abstract record ScriptParameters (base for typed param records)
    ├── ScriptDataBag.cs
    ├── ParameterDescriptor.cs
    ├── ScriptRunConfiguration.cs
    └── ImportScriptProgressEvent.cs
```

---

## Import Ordering (Entity Priority)

The polling worker selects `Pending` rows ordered by entity priority ascending, then `created_at` ascending. Lower-priority rows block higher-priority processing until they are in a terminal state (`Succeeded` or `Failed`).

| EntityType | Priority |
|---|---|
| League | 1 |
| Conference | 2 |
| Division | 3 |
| Team | 4 |
| Stadium | 4 |
| Season | 5 |
| TeamSeason | 6 |
| ScheduledGame | 7 |

Defined in `Application/ImportPriority.cs` (processing concern, not domain). Denormalized as an integer `priority` column on `import_rows` for index-efficient polling.

---

## Neutral Row DTOs

Live in `Application/RowDtos/`. Source-specific parsers and API extractors map to these types. The pipeline's `ResolveAsync` and `LoadAsync` always operate on these canonical types.

| Entity | DTO |
|---|---|
| League | `LeagueRowDto` |
| Conference | `ConferenceRowDto` |
| Division | `DivisionRowDto` |
| Team | `TeamRowDto` |
| Stadium | `StadiumRowDto` |
| Season | `SeasonRowDto` |
| TeamSeason | `TeamSeasonRowDto` |
| ScheduledGame | `ScheduledGameRowDto` |

---

## Stadium CSV Specification

Stadium uses Pattern 1 (flat entity). One row per stadium.

### `StadiumRowDto` fields

```csharp
public record StadiumRowDto(
    string ExternalId,
    string Name,
    string City,
    string? State,
    string Country,
    DateOnly OpenedOn,
    DateOnly? ClosedOn,
    StadiumType Type,
    StadiumOrientation Orientation,
    PlayingSurfaceType PlayingSurface,
    int Elevation,
    int? Capacity,
    int? DimLeftField,
    int? DimLeftCenter,
    int? DimCenter,
    int? DimRightCenter,
    int? DimRightField,
    string? RetrosheetId,
    string? MlbStatsApiId
);
```

### CSV column spec

| Column | Required | Type | Notes |
|---|---|---|---|
| `external_id` | Yes | string | Primary idempotency key. |
| `name` | Yes | string | Max 200 chars. |
| `city` | Yes | string | |
| `state` | No | string | Empty for international venues. |
| `country` | Yes | string | `USA`, `Japan`, `South Korea`, etc. |
| `opened_on` | Yes | ISO-8601 date | |
| `closed_on` | No | ISO-8601 date | Empty = still active. |
| `type` | Yes | enum name | `OpenAir`, `FixedRoof`, `RetractableRoof` |
| `orientation` | Yes | enum name | `N`, `NE`, `E`, `SE`, `S`, `SW`, `W`, `NW` |
| `playing_surface` | Yes | enum name | `NaturalGrass`, `ArtificialTurf`, `Hybrid` |
| `elevation` | Yes | int | Feet above sea level. |
| `capacity` | No | int | Empty = unknown. |
| `dim_lf` | No* | int | *If any `dim_*` present, `dim_lf`, `dim_cf`, `dim_rf` all required. |
| `dim_lc` | No | int | Optional even when other dims present. |
| `dim_cf` | No* | int | |
| `dim_rc` | No | int | |
| `dim_rf` | No* | int | |
| `retrosheet_id` | No | string | |
| `mlb_stats_api_id` | No | string | |

**Dimension consistency rule:** Either all three of `dim_lf`, `dim_cf`, `dim_rf` are empty, or all three are non-empty. Providing some but not all is a parse error.

### `StadiumImportPipeline` behaviour

**`ResolveAsync`:**
- `Blind`: produce `CreateAction` immediately.
- `SkipExisting` / `UpdateExisting` / `FailOnConflict`: call `GetStadiumByExternalId(source, externalId)`.
  - Not found → `CreateAction(RegisterStadiumCommand{...})`.
  - Found + `SkipExisting` → `SkipAction`.
  - Found + `UpdateExisting` → `UpdateAction(UpdateStadiumCommand{...})` (if update is supported, else `SkipAction`).
  - Found + `FailOnConflict` → `FailAction("Conflict: stadium already exists")`.

**`LoadAsync`:**
- `CreateAction` → `RegisterStadium` RPC. Then for each additional non-primary external ID column that is non-empty: `AssignStadiumExternalId`.
- `UpdateAction` → `UpdateStadium` RPC.
- `SkipAction` / `FailAction` → no-op (caller handles counting).

---

## CSV Format Taxonomy

### Pattern 1 — Flat Entity
One file, one row per entity. Compound value objects flattened with prefixes. One external ID column per source. Good for: Stadium, League.

### Pattern 2 — Command-per-File
Each CSV file maps to one command type. Multiple files uploaded sequentially. Files linked by `external_id`. Good for: entities with temporal periods (Team, Player, League/Conference/Division).

**Example for Team:**
- `teams.csv` → `RegisterTeam`
- `team_identities.csv` → `AddTeamIdentityPeriod`

### Pattern 3 — Inline Child Rows
Small, bounded child records encoded as additional columns on the parent row. Covered by Pattern 1's named external ID columns. Do not use for unbounded collections.

---

## Libraries

| Library | Purpose |
|---|---|
| `CsvHelper` | CSV parsing. All parsers use `ClassMap<TDto>` and the standard config above. |
| `System.Threading.Channels` | SSE producer/consumer pipeline. Bounded channel (capacity 1000). In-box, no package. |
| `System.Net.Http.Json` | JSON deserialization from external API responses. In-box. |
| `IHttpClientFactory` + typed clients | External API calls (MLB Stats API, Retrosheet HTTP). One typed client per source. |
| `Microsoft.Extensions.Http.Resilience` | Per-client retry + circuit-breaker policies via `AddResilienceHandler`. 3 retries, exponential backoff. |
| `System.Text.Json` | Serialize `Parameters`, `Configuration`, `StepResults`, `ResolvedAction` to JSONB. |

No Refit. No SignalR. No MassTransit.

---

## Presentation Endpoints

HTTP Minimal API. No gRPC.

### CSV Import

| Method | Path | Description |
|---|---|---|
| `POST` | `/import/jobs` | Upload CSV. Multipart form: `file`, `entityType`, `source`, `conflictMode` (default `SkipExisting`), `failureMode` (default `ContinueOnError`), `allOrNothing` (default `false`). Returns `{ importJobId }`. Auth required. |
| `GET` | `/import/jobs/{id}` | Job status and summary counts. |
| `GET` | `/import/jobs/{id}/rows` | Paginated rows. Query: `status?`, `page`, `pageSize`. |
| `POST` | `/import/jobs/{id}/retry` | Reset all `Failed` rows to `Pending`. Auth required. |

### Import Scripts

| Method | Path | Description |
|---|---|---|
| `GET` | `/import/scripts` | List all registered scripts with parameter descriptors. |
| `GET` | `/import/scripts/{scriptId}` | Describe one script. |
| `POST` | `/import/scripts/{scriptId}/runs` | Invoke. Body: `{ parameters, configuration }`. Returns `{ runId }`. Auth required. |
| `GET` | `/import/scripts/runs` | List runs. Query: `scriptId?`, `status?`, `page`, `pageSize`. |
| `GET` | `/import/scripts/runs/{runId}` | Run detail: status, counters, step results. |
| `GET` | `/import/scripts/runs/{runId}/stream` | SSE event stream. No auth. |
| `POST` | `/import/scripts/runs/{runId}/cancel` | Request cancellation. Auth required. |

---

## Persistence

Three tables. No outbox table.

```sql
import_jobs (
    id              uuid        PRIMARY KEY,
    file_name       text        NOT NULL,
    entity_type     text        NOT NULL,
    source          text        NOT NULL,
    conflict_mode   text        NOT NULL DEFAULT 'SkipExisting',
    failure_mode    text        NOT NULL DEFAULT 'ContinueOnError',
    all_or_nothing  boolean     NOT NULL DEFAULT false,
    status          text        NOT NULL,
    total_rows      int         NOT NULL,
    succeeded_rows  int         NOT NULL DEFAULT 0,
    failed_rows     int         NOT NULL DEFAULT 0,
    created_at      timestamptz NOT NULL,
    completed_at    timestamptz
)

import_rows (
    id              uuid        PRIMARY KEY,
    import_job_id   uuid        NOT NULL REFERENCES import_jobs(id),
    entity_type     text        NOT NULL,
    source          text        NOT NULL,
    external_id     text        NOT NULL,
    raw_payload     jsonb       NOT NULL,
    resolved_action jsonb,                  -- null in normal mode; set after AllOrNothing resolve pass
    status          text        NOT NULL,
    priority        int         NOT NULL,   -- denormalized from ImportPriority
    error_message   text,
    processed_at    timestamptz
)

import_script_runs (
    id                  uuid        PRIMARY KEY,
    script_id           text        NOT NULL,
    script_name         text        NOT NULL,
    parameters          jsonb       NOT NULL,
    configuration       jsonb       NOT NULL,
    status              text        NOT NULL,
    total_items         int,
    processed_items     int         NOT NULL DEFAULT 0,
    succeeded_items     int         NOT NULL DEFAULT 0,
    failed_items        int         NOT NULL DEFAULT 0,
    current_step_index  int         NOT NULL DEFAULT -1,
    step_results        jsonb       NOT NULL DEFAULT '[]',
    error_message       text,
    created_at          timestamptz NOT NULL,
    started_at          timestamptz,
    completed_at        timestamptz
)
```

**Indexes on `import_rows`:**
- `(status, priority, created_at)` — polling worker query.
- `(import_job_id)` — for `GetImportJobRows`.
- `(import_job_id, external_id) UNIQUE` — prevents duplicates within a job.

**Indexes on `import_script_runs`:**
- `(status, created_at)` — script runner polling query.
- `(script_id, created_at DESC)` — list runs by script.

---

## Project Layout

```
ImportService/
├── Domain/
│   ├── ImportJob/
│   │   ├── ImportJob.cs
│   │   └── ImportJobDomainErrors.cs
│   ├── ImportRow/
│   │   ├── ImportRow.cs
│   │   └── ImportRowDomainErrors.cs
│   ├── ImportScriptRun/
│   │   ├── ImportScriptRun.cs
│   │   └── ImportScriptRunDomainErrors.cs
│   ├── Enums/
│   │   ├── EntityType.cs
│   │   ├── ImportSource.cs
│   │   ├── ImportJobStatus.cs
│   │   ├── ImportRowStatus.cs
│   │   ├── ImportScriptRunStatus.cs
│   │   ├── ConflictMode.cs
│   │   ├── FailureMode.cs
│   │   └── StepStatus.cs
│   ├── ValueObjects/
│   │   ├── ImportJobId.cs
│   │   ├── ImportRowId.cs
│   │   └── ImportScriptRunId.cs
│   ├── Events/
│   │   ├── ImportJobCreated.cs
│   │   ├── ImportJobCompleted.cs
│   │   ├── ImportJobFailed.cs
│   │   ├── ImportJobResolutionFailed.cs
│   │   ├── ImportRowStaged.cs
│   │   ├── ImportRowSucceeded.cs
│   │   ├── ImportRowFailed.cs
│   │   ├── ImportRowRetried.cs
│   │   ├── ImportScriptRunCreated.cs
│   │   ├── ImportScriptRunStarted.cs
│   │   ├── ImportScriptRunCompleted.cs
│   │   ├── ImportScriptRunFailed.cs
│   │   └── ImportScriptRunCancelled.cs
│   ├── AggregateRoot.cs
│   ├── Entity.cs
│   ├── ValueObject.cs
│   ├── IDomainEvent.cs
│   ├── OutboxEventTypeAttribute.cs
│   └── DomainException.cs
├── Application/
│   ├── Abstractions/
│   │   ├── Messaging/
│   │   │   ├── ICommand.cs / ICommandHandler.cs
│   │   │   └── IQuery.cs / IQueryHandler.cs
│   │   ├── Repositories/
│   │   │   ├── IImportJobRepository.cs
│   │   │   ├── IImportRowRepository.cs
│   │   │   ├── IImportScriptRunRepository.cs
│   │   │   └── IUnitOfWork.cs
│   │   ├── Contexts/
│   │   │   ├── IImportDbContext.cs
│   │   │   └── IImportDbQueryContext.cs
│   │   ├── Parsing/
│   │   │   ├── ICsvParser.cs
│   │   │   └── ICsvParserFactory.cs
│   │   ├── Pipeline/
│   │   │   ├── IImportPipeline.cs
│   │   │   ├── IImportPipelineDispatcher.cs
│   │   │   ├── ResolvedAction.cs
│   │   │   └── ImportResult.cs
│   │   └── Scripts/
│   │       ├── IImportScript.cs
│   │       ├── IImportScriptRegistry.cs
│   │       ├── IScriptStep.cs
│   │       ├── IRunProgressReporter.cs
│   │       ├── IParameterValidator.cs
│   │       ├── ScriptExecutionContext.cs
│   │       ├── ScriptParameters.cs
│   │       ├── ScriptDataBag.cs
│   │       ├── ParameterDescriptor.cs
│   │       ├── ScriptRunConfiguration.cs
│   │       └── ImportScriptProgressEvent.cs
│   ├── Commands/
│   │   ├── UploadImportFile/
│   │   │   ├── UploadImportFileCommand.cs
│   │   │   ├── UploadImportFileCommandHandler.cs
│   │   │   └── UploadImportFileValidator.cs
│   │   ├── RetryFailedRows/
│   │   │   ├── RetryFailedRowsCommand.cs
│   │   │   ├── RetryFailedRowsCommandHandler.cs
│   │   │   └── RetryFailedRowsValidator.cs
│   │   ├── InvokeImportScript/
│   │   │   ├── InvokeImportScriptCommand.cs
│   │   │   ├── InvokeImportScriptCommandHandler.cs
│   │   │   └── InvokeImportScriptValidator.cs
│   │   └── CancelImportScriptRun/
│   │       ├── CancelImportScriptRunCommand.cs
│   │       ├── CancelImportScriptRunCommandHandler.cs
│   │       └── CancelImportScriptRunValidator.cs
│   ├── Queries/
│   │   ├── GetImportJob/
│   │   ├── GetImportJobRows/
│   │   ├── ListImportScripts/
│   │   ├── GetImportScriptRun/
│   │   └── ListImportScriptRuns/
│   ├── RowDtos/
│   │   ├── LeagueRowDto.cs
│   │   ├── ConferenceRowDto.cs
│   │   ├── DivisionRowDto.cs
│   │   ├── TeamRowDto.cs
│   │   ├── StadiumRowDto.cs
│   │   ├── SeasonRowDto.cs
│   │   ├── TeamSeasonRowDto.cs
│   │   └── ScheduledGameRowDto.cs
│   ├── ImportPriority.cs
│   └── DependencyInjection.cs
├── Infrastructure/
│   ├── Persistence/
│   │   ├── ImportDbContext.cs
│   │   ├── ImportDbContextDesignTimeFactory.cs
│   │   ├── PersistenceModels/
│   │   │   ├── ImportJobPersistenceModel.cs
│   │   │   ├── ImportRowPersistenceModel.cs
│   │   │   └── ImportScriptRunPersistenceModel.cs
│   │   ├── Configurations/
│   │   │   ├── ImportJobConfiguration.cs
│   │   │   ├── ImportRowConfiguration.cs
│   │   │   └── ImportScriptRunConfiguration.cs
│   │   ├── Mappers/
│   │   │   ├── ImportJobMapper.cs / ImportJobRehydrator.cs
│   │   │   ├── ImportRowMapper.cs / ImportRowRehydrator.cs
│   │   │   └── ImportScriptRunMapper.cs / ImportScriptRunRehydrator.cs
│   │   └── Migrations/
│   ├── Repositories/
│   │   ├── ImportJobRepository.cs
│   │   ├── ImportRowRepository.cs
│   │   ├── ImportScriptRunRepository.cs
│   │   ├── SynchronizedRepository.cs
│   │   └── UnitOfWork.cs
│   ├── Parsing/
│   │   ├── Retrosheet/
│   │   │   ├── RetrosheetLeagueParser.cs
│   │   │   ├── RetrosheetConferenceParser.cs
│   │   │   ├── RetrosheetDivisionParser.cs
│   │   │   └── RetrosheetStadiumParser.cs
│   │   ├── MlbStatsApi/
│   │   └── CsvParserFactory.cs
│   ├── Pipeline/
│   │   ├── League/
│   │   │   ├── LeagueImportPipeline.cs
│   │   │   ├── ConferenceImportPipeline.cs
│   │   │   └── DivisionImportPipeline.cs
│   │   ├── Stadium/
│   │   │   └── StadiumImportPipeline.cs
│   │   ├── Team/
│   │   │   └── TeamImportPipeline.cs
│   │   └── ImportPipelineDispatcher.cs
│   ├── Scripts/
│   │   ├── ImportScriptRegistry.cs
│   │   ├── ImportScriptRunChannelRegistry.cs
│   │   ├── RunProgressReporter.cs
│   │   ├── ParameterValidator.cs
│   │   ├── ApiClients/
│   │   │   ├── MlbStatsApi/
│   │   │   │   └── MlbStatsApiClient.cs
│   │   │   └── Retrosheet/
│   │   │       └── RetrosheetApiClient.cs
│   │   └── Definitions/              -- one directory per script
│   │       ├── MlbStadiumsScript/
│   │       │   ├── MlbStadiumsScript.cs
│   │       │   └── FetchMlbStadiumsStep.cs
│   │       └── MlbTeamsScript/
│   │           ├── MlbTeamsScript.cs
│   │           └── FetchMlbTeamsStep.cs
│   ├── BackgroundServices/
│   │   ├── ImportPollingWorker.cs     -- CSV row processor
│   │   ├── ImportPollingOptions.cs
│   │   ├── ImportScriptRunner.cs     -- script run executor
│   │   └── ImportScriptRunnerOptions.cs
│   └── DependencyInjection.cs
└── Presentation/
    ├── Endpoints/
    │   ├── ImportJobEndpoints.cs
    │   ├── ImportScriptEndpoints.cs
    │   ├── ImportScriptRunEndpoints.cs
    │   └── ImportScriptStreamEndpoints.cs
    ├── Validators/
    │   ├── UploadImportFileRequestValidator.cs
    │   ├── RetryFailedRowsRequestValidator.cs
    │   └── InvokeImportScriptRequestValidator.cs
    ├── DependencyInjection.cs
    └── Program.cs
```

---

## Retrosheet CSV Shapes (Phase 1)

### leagues.csv → `LeagueRowDto`

| Column | Field | Notes |
|---|---|---|
| `external_id` | `ExternalId` | e.g. `NL`, `AL` |
| `name` | `Name` | e.g. `National League` |
| `abbreviation` | `Abbreviation` | |

### conferences.csv → `ConferenceRowDto`

| Column | Field | Notes |
|---|---|---|
| `external_id` | `ExternalId` | |
| `name` | `Name` | |
| `league_external_id` | `LeagueExternalId` | Foreign ref |
| `effective_from` | `EffectiveFrom` | ISO-8601 date |

### divisions.csv → `DivisionRowDto`

| Column | Field | Notes |
|---|---|---|
| `external_id` | `ExternalId` | |
| `name` | `Name` | |
| `conference_external_id` | `ConferenceExternalId` | Foreign ref |
| `effective_from` | `EffectiveFrom` | ISO-8601 date |

---

## Invariants Summary

| Aggregate | Invariant |
|---|---|
| `ImportJob` | `TotalRows > 0` |
| `ImportJob` | `SucceededRows + FailedRows <= TotalRows` |
| `ImportJob` | `MarkResolving()` only valid when `AllOrNothing = true` |
| `ImportJob` | Status one-way: `Pending → [Resolving →] Processing → Completed\|Failed`, `Resolving → ResolutionFailed` |
| `ImportRow` | `ExternalId` non-empty |
| `ImportRow` | `RawPayload` non-empty valid JSON |
| `ImportRow` | `(ImportJobId, ExternalId)` unique within a job |
| `ImportRow` | Status one-way except `Failed → Pending` (retry) |
| `ImportScriptRun` | `CurrentStepIndex` only advances |
| `ImportScriptRun` | Status one-way: `Pending → Running → Completed\|Failed\|Cancelled` |
| Processing order | Rows at priority N blocked while rows at priority < N are `Pending` or `Processing` |

---

## Open Questions

| Question | Recommendation |
|---|---|
| `UpdateExisting` conflict mode requires update RPCs on target services. Which services expose them? | Defer. Build `UpdateExisting` support in the pipeline only when the target service exposes an update command. The mode is accepted in the API; pipelines that don't implement it fall back to `SkipExisting` + log warning. |
| Per-item row tracking for script runs? | Deferred. `ImportScriptRun` tracks aggregate counters only. If per-item history is needed, add `import_script_run_items` table modelled after `import_rows`. |
| Auth mechanism — JWT bearer or API key? | Deferred — match whatever the other services adopt. |
| Retry backoff for `ImportPollingWorker`? | Start with immediate retry; add exponential backoff if noisy failures emerge. |
| Should `ResolutionFailed` jobs be retryable? | No — re-upload a corrected CSV as a new job. `RetryFailedRows` is not applicable to `ResolutionFailed`. |
| Pagination strategy for `GetImportJobRows` — cursor vs. offset? | Start with offset; switch if jobs exceed ~10k rows. |
| Should script runs enforce at most one concurrent run per script? | Yes — enforced by the runner: skip a script if an `import_script_runs` row with `status = Running` and the same `script_id` already exists. |
| External API base URLs and keys? | `appsettings.json → ExternalApis:MlbStatsApi:BaseUrl` etc. Injected into typed `HttpClient` registrations. Never hardcoded in step implementations. |

---

## Implementation Status

### Build phases (use `/construct-service` per phase)

| Phase | Scope |
|---|---|
| 1 | Core infrastructure + CSV League import: all four layers, `ImportJob`/`ImportRow` aggregates, ETL pipeline abstractions, `AllOrNothing` resolve-then-load protocol, Retrosheet league/conference/division parsers + pipelines, EF initial migration |
| 2 | CSV Stadium import: `StadiumRowDto`, Retrosheet stadium parser, `StadiumImportPipeline` |
| 3 | CSV Team import: Pattern 2 multi-file |
| 4 | CSV Season + TeamSeason + ScheduledGame import |
| 5 | Import Scripts: `ImportScriptRun` aggregate, `ImportScriptRunner`, SSE infrastructure, `IImportScript`/`IScriptStep` framework |
| 6 | First script implementations: `MlbStadiumsScript`, `MlbTeamsScript` |
