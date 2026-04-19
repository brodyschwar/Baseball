# CLAUDE.md — Import Service

Administrative data-ingestion service. Accepts structured files (CSV) and drives automated API-based import scripts to seed reference data by calling the authoritative reference-service gRPC commands. This service is the ingestion pipeline — it is how the reference data gets seeded.

Business rules and domain validation are enforced by the target services. ImportService is a translator and orchestrator, not a validator of baseball domain rules. Its job is to extract, resolve conflicts, and faithfully deliver import items to the correct gRPC endpoint in the correct order.

**Import scripts target the larger domain entities:** `Stadium`, `Team`, `Player`, `ScheduledGame`.

Out of scope: live game data, roster updates, any data that is not reference data, league/conference/division data (owned entirely by LeagueService; not imported via this service).

---

## Architecture

**Clean Architecture + DDD + CQRS**, per repo conventions. Dependency rule and layer structure follow `PlayerService`, with two intentional deviations.

**Deviation 1 — HTTP Minimal API, not gRPC.** File upload is the primary CSV intake path. gRPC is unsuitable for multipart file streaming. The Presentation layer uses ASP.NET Core Minimal API endpoints. The in-house CQRS dispatcher, command/query handler pattern, `ErrorOr` returns, and FluentValidation validators are identical to other services — only the transport differs.

**Deviation 2 — No Kafka / outbox.** Domain events raised by aggregates are **not** published to Kafka. Import lifecycle events are internal administrative concerns — no downstream service subscribes to them. The outbox infrastructure is omitted entirely. `IDomainEvent` / `OutboxEventTypeAttribute` exist in the Domain layer for consistency, but there is no outbox table, no poller, and no `Baseball.Messaging` reference.

**Tech stack:** .NET 10, PostgreSQL via EF Core 10 (Npgsql), `ErrorOr`, `FluentValidation`, Serilog, `System.Threading.Channels`, `Microsoft.Extensions.Http.Resilience` (Polly). In-house CQRS dispatcher (no MediatR). gRPC client packages from `Baseball.Contracts.*` referenced only in Infrastructure.

**Auth / tenancy:** No auth currently implemented. Auth mechanism (JWT bearer or API key) is deferred — will match whatever the other services adopt.

**Outbound gRPC endpoints** — configured under `ServiceEndpoints` in `appsettings.json`:

| Service | gRPC address |
|---|---|
| LeagueService | `http://localhost:5100` |
| PlayerService | `http://localhost:5200` |
| TeamService | `http://localhost:5300` |
| StadiumService | `http://localhost:5400` |
| SeasonService | `http://localhost:5500` |

ImportService has **no gRPC listener** — HTTP/1.1 only. No Kestrel endpoint configuration required.

**Reference implementation:** `PlayerService` (same Clean Architecture + DDD pattern; ImportService is the non-gRPC variant).

---

## Domain Model

### Aggregate: `ImportJob` (root)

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

Tracks a single batch CSV import. `ImportRow` is a separate aggregate (not a child entity) because the worker queries rows directly by priority and status — a cross-aggregate query — and each row has its own lifecycle.

**Factory:** `ImportJob.Create(fileName, entityType, source, totalRows, conflictMode, failureMode, allOrNothing, timeProvider)`.

**Mutating methods:**

| Method | Notes |
|---|---|
| `MarkResolving()` | `Pending → Resolving`. Only when `AllOrNothing = true`. |
| `MarkResolutionFailed(timeProvider)` | `Resolving → ResolutionFailed`. Terminal. Raises `ImportJobResolutionFailed`. |
| `MarkProcessing()` | `Pending → Processing` (normal) or `Resolving → Processing` (post-clean-resolution). Idempotent if already `Processing`. |
| `RecordRowRetried()` | Decrements `FailedRows`. Transitions from `Failed` back to `Processing` if there are remaining failed rows. |
| `RecordRowOutcome(succeeded, timeProvider)` | Increments `SucceededRows` or `FailedRows`. Auto-transitions to `Completed` or `Failed` when `SucceededRows + FailedRows == TotalRows`. Raises `ImportJobCompleted` or `ImportJobFailed`. |
| `MarkFailed(timeProvider)` | `Processing → Failed`. Terminal. Only for `StopOnFirstFailure` abort. Raises `ImportJobFailed`. |

**Invariants:** `TotalRows > 0`. `SucceededRows + FailedRows <= TotalRows`. `MarkResolving()` only valid when `AllOrNothing = true`. Status is one-way except as documented.

**`ImportJobStatus` enum:** `Pending`, `Resolving`, `ResolutionFailed`, `Processing`, `Completed`, `Failed`.

- `Resolving` — only when `AllOrNothing = true`; the worker is running the Resolve pass.
- `ResolutionFailed` — terminal; at least one row resolved to `FailAction` before any writes.
- `Failed` — terminal; processing complete but at least one row failed to load.

---

### Aggregate: `ImportRow` (root)

```
ImportRow (AggregateRoot<ImportRowId>)
├── ImportJobId       (reference — not a navigation property in domain)
├── EntityType        (EntityType enum — denormalized)
├── Source            (ImportSource enum — denormalized)
├── ExternalId        (string — stable key from source system; idempotency key)
├── RawPayload        (string — neutral RowDto serialized as JSON)
├── ResolvedAction    (string? — serialized ResolvedAction JSON; set after AllOrNothing Resolve phase)
├── Status            (ImportRowStatus enum)
├── ErrorMessage      (string?)
├── ProcessedAt       (DateTimeOffset?)
└── CreatedAt         (DateTimeOffset)
```

`ResolvedAction` is persisted on the row after the Resolve phase in `AllOrNothing` mode. The Load phase reads it back rather than re-resolving. In normal mode, resolve and load happen in sequence in the same worker tick and the field remains null.

**Factory:** `ImportRow.Stage(importJobId, entityType, source, externalId, rawPayload, timeProvider)`.

**Mutating methods:**

| Method | Notes |
|---|---|
| `MarkResolving()` | `Pending → Resolving`. AllOrNothing mode only. |
| `MarkResolved(serializedAction)` | `Resolving → Pending` (re-queued for load). Stores serialized resolved action. |
| `MarkProcessing()` | `Pending → Processing`. No-op if already `Processing` or `Succeeded` (re-entrant safety). |
| `MarkSucceeded(processedAt, timeProvider)` | `Processing → Succeeded`. Raises `ImportRowSucceeded`. |
| `MarkFailed(errorMessage, processedAt, timeProvider)` | `Processing → Failed`. Raises `ImportRowFailed`. |
| `ResetForRetry(timeProvider)` | `Failed → Pending`. Clears `ErrorMessage`, `ProcessedAt`, and `ResolvedAction`. Raises `ImportRowRetried`. |

**Invariants:** `ExternalId` non-empty. `RawPayload` non-empty. `(ImportJobId, ExternalId)` unique within a job (enforced by DB unique index).

**`ImportRowStatus` enum:** `Pending`, `Resolving`, `Processing`, `Succeeded`, `Failed`.

---

### Aggregate: `ImportScriptRun` (root)

```
ImportScriptRun (AggregateRoot<ImportScriptRunId>)
├── ScriptId          (string — slug matching IImportScript.Id)
├── ScriptName        (string — denormalized display name)
├── ParametersJson    (string — run parameters serialized as JSON)
├── ConflictMode      (ConflictMode enum)
├── FailureMode       (FailureMode enum)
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

Tracks one invocation of a named import script. Scripts do **not** create `ImportJob`/`ImportRow` records — script runs track their own counters and step results.

**Factory:** `ImportScriptRun.Create(scriptId, scriptName, parametersJson, conflictMode, failureMode, timeProvider)`.

**Mutating methods:**

| Method | Notes |
|---|---|
| `MarkStarted(timeProvider)` | `Pending → Running`. Raises `ImportScriptRunStarted`. |
| `BeginStep(stepIndex, stepName, startedAt)` | Updates `CurrentStepIndex`, appends a running `StepRunResult` entry. |
| `SetTotalItems(total)` | Sets or updates `TotalItems`. Can only increase. |
| `RecordItemOutcome(succeeded)` | Increments `ProcessedItems` + `SucceededItems` or `FailedItems`. |
| `CompleteStep(stepIndex, completedAt, status, errorMessage?)` | Finalizes the matching `StepRunResult` entry. |
| `MarkCompleted(timeProvider)` | `Running → Completed`. Raises `ImportScriptRunCompleted`. |
| `MarkFailed(errorMessage, timeProvider)` | `Running → Failed`. Raises `ImportScriptRunFailed`. |
| `MarkCancelled(timeProvider)` | `Running → Cancelled`. Raises `ImportScriptRunCancelled`. |

**`ImportScriptRunStatus` enum:** `Pending`, `Running`, `Completed`, `Failed`, `Cancelled`.

### Value object: `StepRunResult`

```
StepRunResult (record — stored as JSONB array; no separate table)
├── StepIndex      (int)
├── StepName       (string)
├── StartedAt      (DateTimeOffset)
├── CompletedAt    (DateTimeOffset?)
├── Status         (StepStatus: Running | Completed | Failed | Skipped)
├── ItemsProduced  (int)
├── Succeeded      (int)
├── Failed         (int)
└── ErrorMessage   (string?)
```

Immutable record. Updates via replacement using `record with` pattern.

---

## Commands

| Command | Notes |
|---|---|
| `UploadImportFileCommand(fileName, entityType, source, csvStream, conflictMode, failureMode, allOrNothing)` | Creates `ImportJob`, parses CSV via `ICsvParserFactory`, stages all `ImportRow` aggregates. All in one transaction. Defaults: `conflictMode = SkipExisting`, `failureMode = ContinueOnError`, `allOrNothing = false`. Returns `ImportJobId`. |
| `RetryFailedRowsCommand(importJobId)` | Resets all `Failed` rows to `Pending` via `ResetForRetry()`. Only valid for jobs in `Failed` status — not `ResolutionFailed`. |
| `InvokeImportScriptCommand(scriptId, parameters, configuration)` | Validates parameters against the script's `ParameterDescriptor` list, creates `ImportScriptRun`, queues for execution. Returns `ImportScriptRunId`. |
| `CancelImportScriptRunCommand(runId)` | Signals cancellation of a running or pending script run. |

---

## Queries

| Query | Notes |
|---|---|
| `GetImportJobQuery(importJobId)` | Returns `ImportJobDto` with status and summary counts. |
| `GetImportJobRowsQuery(importJobId, status?, page, pageSize)` | Paginated `ImportRowDto` list, optionally filtered by status. |
| `GetPendingRowsBatchQuery(batchSize)` | Returns priority-ordered pending rows. Used internally by `ImportPollingWorker`. |
| `GetImportScriptQuery(scriptId)` | Returns `ImportScriptDto` with parameter descriptors. |
| `ListImportScriptsQuery()` | Lists all registered scripts. |
| `GetImportScriptRunQuery(runId)` | Returns `ImportScriptRunDto` with step results and counters. |
| `ListImportScriptRunsQuery(scriptId?, status?, page, pageSize)` | Paginated list of script runs, optionally filtered. |

---

## Domain Events (internal — not published to Kafka)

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

Events are raised on aggregates but **not** persisted to an outbox or published to Kafka. The `OutboxEventTypeAttribute` discriminators exist for consistency with the other services but serve no runtime role here.

---

## HTTP Endpoints

HTTP Minimal API. No gRPC.

### CSV Import

| Method | Path | Description |
|---|---|---|
| `POST` | `/import/jobs` | Upload CSV. Multipart form: `file`, `entityType`, `source`, `conflictMode` (default `SkipExisting`), `failureMode` (default `ContinueOnError`), `allOrNothing` (default `false`). Returns `{ importJobId }`. |
| `GET` | `/import/jobs/{id}` | Job status and summary counts. |
| `GET` | `/import/jobs/{id}/rows` | Paginated rows. Query: `status?`, `page`, `pageSize`. |
| `POST` | `/import/jobs/{id}/retry` | Reset all `Failed` rows to `Pending`. |

### Import Scripts

| Method | Path | Description |
|---|---|---|
| `GET` | `/import/scripts` | List all registered scripts with parameter descriptors. |
| `GET` | `/import/scripts/{scriptId}` | Describe one script. |
| `POST` | `/import/scripts/{scriptId}/runs` | Invoke script. Body: `{ parameters?, configuration? }`. Returns `{ runId }`. |
| `GET` | `/import/scripts/runs` | List runs. Query: `scriptId?`, `status?`, `page`, `pageSize`. |
| `GET` | `/import/scripts/runs/{runId}` | Run detail: status, counters, step results. |
| `GET` | `/import/scripts/runs/{runId}/stream` | SSE event stream. No auth required. |
| `POST` | `/import/scripts/runs/{runId}/cancel` | Request cancellation. |

---

## Enums

### `EntityType`
`Team`, `Stadium`, `Season`, `TeamSeason`, `ScheduledGame`

### `ImportSource`
`Retrosheet`, `MlbStatsApi`

### `ConflictMode`

| Value | Resolve behaviour |
|---|---|
| `Blind` | Skip the `GetByExternalId` call. Issue create command directly. Best for first-seed runs — zero extra round-trips. |
| `SkipExisting` | Call `GetByExternalId`. If found → `SkipAction`. If not found → `CreateAction`. *Default.* |
| `UpdateExisting` | Call `GetByExternalId`. If found → `UpdateAction`. If not found → `CreateAction`. Falls back to `SkipExisting` + warning for pipelines that don't implement an update path. |
| `FailOnConflict` | Call `GetByExternalId`. If found → `FailAction`. If not found → `CreateAction`. Forces manual review before any writes. |

### `FailureMode`

| Value | Behaviour |
|---|---|
| `ContinueOnError` | Failed items are recorded; execution continues to the next item. *Default.* |
| `StopOnFirstFailure` | Any item failure immediately halts processing. Remaining items left `Pending`. |

### `AllOrNothing` (bool, `ImportJob` only)

When `true`, the worker runs a full Resolve pass before any Load call. If any row produces a `FailAction`, the entire job is aborted before any writes occur. `AllOrNothing` is a CSV-only concept. Script runs use `FailureMode` for equivalent control.

---

## Registered Import Scripts

| Script ID | Class | Purpose |
|---|---|---|
| `slow-counter` | `SlowCounterScript` | Test/demo script only. Counts items with configurable delay and failure rate. Parameters: `itemCount` (required int), `delayMs` (optional, default 200 ms), `failEvery` (optional, default 0 = no failures). |
| `seamheads-stadiums` | `SeamheadsStadiumScript` | Imports stadiums from the Seamheads Ballpark Register (Parks.csv + ParkConfig.csv). Reads two CSV files from the server filesystem, diffs consecutive ParkConfig rows to produce minimal attribute periods, and calls `RegisterStadium` / `CloseStadium` on StadiumService. Parameters: `parksFilePath` (required string), `parkConfigFilePath` (required string), `defaultCountry` (optional, default `"USA"`), `defaultSurface` (optional, default `"NaturalGrass"`), `defaultRoofType` (optional, default `"OpenAir"`). |
| `mlb-stats-api-players` | `MlbStatsApiPlayersScript` | Imports players from the MLB Stats API for a range of seasons. Fetches all players active in each season year, deduplicates across years by MLB player ID, and calls `RegisterPlayer` on PlayerService. Not CSV-based — no `EntityType` or `ImportSource` filter applies at the job level. Parameters: `seasonFrom` (required int), `seasonTo` (required int, inclusive). |

---

## Import Ordering (Entity Priority)

Rows are polled ordered by priority ascending, then `created_at` ascending. Lower-priority entity types block higher-priority processing — if any rows for priority N are still `Pending` or `Processing`, rows for priority > N are not dequeued. Priority is denormalized onto `import_rows` as an integer column for index-efficient polling.

| EntityType | Priority |
|---|---|
| `Team` | 1 |
| `Stadium` | 1 |
| `Season` | 2 |
| `TeamSeason` | 3 |
| `ScheduledGame` | 4 |

---

## Neutral Row DTOs

Live in `Application/RowDtos/`. Source-specific parsers map to these types. The pipeline's `ResolveAsync` and `LoadAsync` always operate on these canonical types. All implement `IHasExternalId` for external ID extraction without reflection.

| Entity | DTO | Status |
|---|---|---|
| `Stadium` | `StadiumRowDto` | Implemented |
| `Team` | `TeamRowDto` | Not yet implemented |
| `Season` | `SeasonRowDto` | Not yet implemented |
| `TeamSeason` | `TeamSeasonRowDto` | Not yet implemented |
| `ScheduledGame` | `ScheduledGameRowDto` | Not yet implemented |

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
    processed_at    timestamptz,
    created_at      timestamptz NOT NULL
)

import_script_runs (
    id                  uuid        PRIMARY KEY,
    script_id           text        NOT NULL,
    script_name         text        NOT NULL,
    parameters_json     jsonb       NOT NULL,
    conflict_mode       text        NOT NULL,
    failure_mode        text        NOT NULL,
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

Indexes:
- `import_jobs`: `(status)` — status-filtered polling
- `import_rows`: `(status, priority, created_at)` — polling worker query; `(import_job_id)`; `(import_job_id, external_id) UNIQUE` — prevents duplicate external IDs within a job
- `import_script_runs`: `(status, created_at)` — script runner polling; `(script_id, created_at DESC)` — list runs by script newest-first

---

## Design Notes

### The ETL Pipeline

Every import operation — whether sourced from a CSV file or an external API — is modelled as three phases: **Extract → Resolve → Load**. These phases are explicit, independently testable, and reused by both the CSV polling worker and the script runner.

```
Extract   → IAsyncEnumerable<TDto>         source-specific; CSV or API
Resolve   → ResolvedAction                 conflict-check + intent construction; no writes
Load      → ImportResult                   execute the pre-resolved action; writes only
```

Separating Resolve from Load enables `AllOrNothing`: run the Resolve phase for every row first, check for any `FailAction`, then commit to loading only if the plan is clean. Neither phase duplicates the other's logic.

**`IImportPipeline<TDto>`** implements both phases. `ResolveAsync(TDto row, ConflictMode mode, ct)` does the conflict check and constructs the command object — no writes. `LoadAsync(ResolvedAction action, ct)` executes exactly what `ResolveAsync` decided.

**`ResolvedAction`** — the intermediate value connecting Resolve and Load. Subtypes:
- `CreateAction(EntityType, object Command)` — issue a create command to the target service
- `UpdateAction(EntityType, object Command)` — issue an update command (requires existing entity ID)
- `SkipAction(EntityType, string Reason)` — entity already exists; no write; counts as succeeded
- `FailAction(EntityType, string Reason)` — cannot import; counts as failed

`Command` is `object` on the base type to allow runtime dispatch through `IImportPipelineDispatcher` without exposing generic type parameters at the dispatcher boundary. Each `IImportPipeline<TDto>` implementation casts internally to its known command type.

**`IImportPipelineDispatcher`** is used by the polling worker and script runner, which operate on rows that have lost their compile-time DTO type. The Infrastructure implementation maintains a `Dictionary<EntityType, IPipelineDispatchEntry>` populated by DI. `PipelineDispatchEntry<TDto>` (internal non-generic wrapper) deserializes `ImportRow.RawPayload` to `TDto` via JSON and delegates to the typed pipeline.

**`ResolvedAction` serialization:** Stored as JSONB on `ImportRow.resolved_action` for `AllOrNothing` mode. Polymorphic JSON using a `$type` discriminator (`"create"`, `"update"`, `"skip"`, `"fail"`). Handled by `ResolvedActionJsonConverter`.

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
    for each FailAction row: row.MarkFailed("[Resolution] " + reason, now, timeProvider)
    MarkResolutionFailed(job, timeProvider) → terminal; job done

  if all rows resolved cleanly (no FailAction):
    MarkProcessing(job)
    → continue to normal execution phase below
```

In the execution phase, each row already has a serialized `ResolvedAction`. The dispatcher reads it back and calls `LoadAsync` without re-calling `ResolveAsync`.

### Normal Worker Flow

```
loop:
  create DI scope
  GetPendingRowsBatchAsync(batchSize)   ← priority-ordered; blocks on lower-priority Pending rows
  for each row:
    row.MarkProcessing()
    action ← (row.ResolvedAction is set)
                ? deserialize(row.ResolvedAction)
                : await dispatcher.ResolveAsync(row, job.ConflictMode)
    if action is SkipAction:  row.MarkSucceeded(now, timeProvider)
    if action is FailAction:  row.MarkFailed(reason, now, timeProvider)
    if action is Create/Update:
      result ← await dispatcher.LoadAsync(action)
      result.IsSuccess → row.MarkSucceeded(now, timeProvider)
      !result.IsSuccess → row.MarkFailed(result.ErrorMessage, now, timeProvider)
    job.RecordRowOutcome(succeeded, timeProvider)
    if job.FailureMode = StopOnFirstFailure AND !succeeded:
      abort batch; leave remaining rows Pending; job.MarkFailed(timeProvider)
  delay PollingIntervalSeconds
```

Worker polls every `ImportPollingOptions.PollingIntervalSeconds` (default: 5s) with a batch size of `ImportPollingOptions.BatchSize` (default: 50).

### Script Framework

Scripts implement `IImportScript<TParams>` where `TParams : ScriptParameters`. The non-generic base `IImportScript` is used by the runner and registry. Default Interface Methods bridge the two interfaces — script classes do not override them.

**Key abstractions:**

```csharp
// Non-generic base — used by runner and registry
public interface IImportScript
{
    string Id { get; }      // stable slug, e.g. "mlb-stadiums"
    string Name { get; }
    string Description { get; }
    IReadOnlyList<EntityType> EntityTypes { get; }
    IReadOnlyList<ImportSource> SupportedSources { get; }
    IReadOnlyList<ParameterDescriptor> Parameters { get; }
    IReadOnlyList<IScriptStep> BuildSteps(IServiceProvider scope);
    ScriptExecutionContext CreateContext(ImportScriptRunId runId,
        IReadOnlyDictionary<string, string> rawParameters,
        ScriptRunConfiguration configuration,
        ScriptDataBag bag, IRunProgressReporter reporter);
}

// Strongly-typed variant — script classes implement this
public interface IImportScript<TParams> : IImportScript where TParams : ScriptParameters
{
    TParams ParseParameters(IReadOnlyDictionary<string, string> raw);
    IReadOnlyList<IScriptStep<TParams>> BuildTypedSteps(IServiceProvider scope);
    // DIMs bridge to base interface; scripts do not override
}
```

**`ScriptExecutionContext`** carries `RunId`, `RawParameters`, `Configuration` (`ScriptRunConfiguration`), `ScriptDataBag`, and `IRunProgressReporter`. The typed subclass `ScriptExecutionContext<TParams>` adds `TParams Parameters` — parsed once at run start, strongly typed, no string conversion needed inside steps.

**`ScriptDataBag`** — typed `Dictionary<string, object>` (`Set<T>`, `TryGet<T>`) for inter-step data passing. Step 1 writes item IDs into the bag; Step 2 reads them.

**`ParameterDescriptor`** drives both the API contract and `IParameterValidator` (string-level validation before `ParseParameters` is called). Types: `Integer`, `String`, `Date`, `Boolean`.

### `ImportScriptRunner` Worker Flow

```
loop:
  create DI scope
  GetNextPendingAsync → oldest Pending ImportScriptRun
  if none: delay PollingIntervalSeconds; continue

  guard: skip if HasRunningRunAsync(scriptId) → leave as Pending; try again later

  resolve IImportScript via IImportScriptRegistry
  if not found: MarkFailed("Script not registered", timeProvider)

  validate parameters via IParameterValidator
  if invalid: MarkFailed(validation errors, timeProvider)

  MarkStarted(run, timeProvider)
  register Channel<ImportScriptProgressEvent> in ImportScriptRunChannelRegistry
  context ← script.CreateContext(run.Id, rawParameters, configuration, bag, reporter)

  for each step in script.BuildSteps(scope):
    run.BeginStep(index, step.Name, now)
    await step.ExecuteAsync(context, ct)
    if FailureMode = StopOnFirstFailure AND run.FailedItems > 0:
      run.CompleteStep(index, now, Failed)
      run.MarkFailed("StopOnFirstFailure triggered", timeProvider)
      write terminal SSE event; complete channel; break
    run.CompleteStep(index, now, Completed)

  if not already failed: run.MarkCompleted(now, timeProvider)
  write terminal SSE event; complete channel
```

On startup, `ImportScriptRunner` recovers orphaned runs left in `Running` state (marks them `Failed`). Only one run per script executes at a time — a second invocation while one is `Running` is queued as `Pending` and picked up after completion.

Worker polls every `ImportScriptRunnerOptions.PollingIntervalSeconds` (default: 5s). Progress reporter flushes to DB every `FlushIntervalItems` items or `FlushIntervalSeconds` seconds (default: 50 items or 10 seconds).

### SSE Progress Streaming

**Endpoint:** `GET /import/scripts/runs/{runId}/stream`
- `Content-Type: text/event-stream`, `Cache-Control: no-cache`, `X-Accel-Buffering: no`
- No auth required (informational stream)

`ImportScriptRunChannelRegistry` is a singleton `ConcurrentDictionary<ImportScriptRunId, Channel<ImportScriptProgressEvent>>`. Bounded channel (capacity 1000, `DropOldest` strategy). The runner writes events; the SSE endpoint drains via `await foreach`.

- If run is already terminal (Completed/Failed/Cancelled) → write synthetic terminal event immediately; close.
- If run is Pending/Running but no live channel → write `retry: 2000\n\n` (client-side retry hint).
- If run is Running and channel exists → drain and stream events as SSE frames.

SSE event types (JSON payload in `data:` field): `progress`, `step-started`, `step-completed`, `message`, `completed`, `failed`. Channel writes are best-effort; client disconnects are swallowed.

### `seamheads-stadiums` Script

Source: [Seamheads Ballpark Register](https://www.seamheads.com/ballparks/) — two CSV files downloaded from the project.

**Input files:**
- `Parks.csv` — one row per park: `park_id` (Retrosheet ID), `name`, `city`, `state`, open/close year.
- `ParkConfig.csv` — one row per park-season: `park_id`, `year`, surface, roof type, capacity, dimensions (LF/LC/CF/RC/RF), orientation, elevation.

**Step: `RegisterStadiumsStep`**
1. Parse both files with CsvHelper.
2. Group `ParkConfig` rows by `park_id`; sort by year ascending.
3. Diff consecutive config rows — only emit a new attribute period when a field value changes. This produces the minimal `AttributePeriod[]` list required by `RegisterStadiumCommand`.
4. For each park in `Parks.csv`:
   - Validate opening date and elevation are present.
   - Apply `ConflictMode`: `Blind` → `RegisterStadium` directly; `SkipExisting` / `FailOnConflict` → call `GetStadiumByExternalId(Retrosheet, park_id)` first.
   - Issue `RegisterStadium` RPC with attribute periods, using `defaultCountry` / `defaultSurface` / `defaultRoofType` for any fields not present in `ParkConfig`.
   - If `Parks.csv` has an END year: issue `CloseStadium` RPC immediately after registration.
5. Log a warning for any `ParkConfig` row whose `park_id` has no matching entry in `Parks.csv`.
6. Respects `FailureMode.StopOnFirstFailure`.

**gRPC endpoints called:** `StadiumQueryService.GetStadiumByExternalId`, `StadiumCommandService.RegisterStadium`, `StadiumCommandService.CloseStadium`.

---

### `mlb-stats-api-players` Script

Source: [MLB Stats API](https://statsapi.mlb.com) — public HTTP JSON API.

**Step: `RegisterPlayersStep`**
1. For each season year in `[seasonFrom, seasonTo]`, call `MlbStatsApiClient.GetPlayersForSeasonAsync(year)`.
2. Deduplicate across years by MLB player ID — a player active in multiple seasons appears once.
3. Validate required biographical fields: `birthDate`, `birthCity`, `birthCountry`. Skip (with warning) if missing.
4. For each unique player:
   - Apply `ConflictMode`: `Blind` → `RegisterPlayer` directly; `SkipExisting` / `FailOnConflict` → call `GetPlayerByExternalId(MlbStatsApi, playerId)` first. `UpdateExisting` is logged as a warning and falls back to skip.
   - Issue `RegisterPlayer` RPC to PlayerService.
5. Respects `FailureMode.StopOnFirstFailure`.

This script does not use `ICsvParser` or the `IImportPipeline` framework — it fetches data directly from the external API inside the step. `EntityTypes` is empty (`[]`) because no `EntityType` enum value for `Player` exists; players are outside the CSV import pipeline's entity priority ordering.

**gRPC endpoints called:** `PlayerQueryService.GetPlayerByExternalId`, `PlayerCommandService.RegisterPlayer`.

**External HTTP client:** `MlbStatsApiClient` (typed `HttpClient`). Base URL configured under `ExternalApis:MlbStatsApi:BaseUrl` (default `https://statsapi.mlb.com`). Resilience: 3 retries with exponential backoff via `Microsoft.Extensions.Http.Resilience`.

---

### CSV Parsing

All parsers use **CsvHelper** with standard configuration:
```csharp
new CsvConfiguration(CultureInfo.InvariantCulture)
{
    HasHeaderRecord = true,
    TrimOptions = TrimOptions.Trim,
    MissingFieldFound = null,
    HeaderValidated = null,
    PrepareHeaderForMatch = args => args.Header.ToLowerInvariant().Replace("_", ""),
}
```

Implementations live in `Infrastructure/Parsing/<Source>/`. Each parser owns an inner `ClassMap<TDto>`. Parse errors surface as `CsvHelperException` caught by `UploadImportFileCommandHandler` and converted to `ErrorOr` validation errors with row number and offending field.

`ICsvParserFactory.TryGetParser(entityType, source, out parser)` returns `false` (not throws) when no parser is registered for that combination → `Error.Validation` in the command handler.

**Currently implemented parsers:** None. No concrete `ICsvParser<T>` implementations exist yet.

### Stadium CSV Specification

Stadium uses **Pattern 1** (flat entity). One row per stadium.

| Column | Required | Type | Notes |
|---|---|---|---|
| `external_id` | Yes | string | Primary idempotency key. |
| `name` | Yes | string | Max 200 chars. |
| `city` | Yes | string | |
| `state` | No | string | Empty for international venues. |
| `country` | Yes | string | `USA`, `Japan`, etc. |
| `opened_on` | Yes | ISO-8601 date | |
| `closed_on` | No | ISO-8601 date | Empty = still active. |
| `type` | Yes | enum name | `OpenAir`, `FixedRoof`, `RetractableRoof` |
| `orientation` | Yes | enum name | `N`, `NE`, `E`, `SE`, `S`, `SW`, `W`, `NW` |
| `playing_surface` | Yes | enum name | `NaturalGrass`, `ArtificialTurf`, `Hybrid` |
| `elevation` | Yes | int | Feet above sea level. |
| `capacity` | No | int | Empty = unknown. |
| `dim_lf` | No* | int | *If any `dim_*` present, `dim_lf`, `dim_cf`, `dim_rf` all required. |
| `dim_lc` | No | int | |
| `dim_cf` | No* | int | |
| `dim_rc` | No | int | |
| `dim_rf` | No* | int | |
| `retrosheet_id` | No | string | |
| `mlb_stats_api_id` | No | string | |

**Dimension consistency rule:** Either all three of `dim_lf`, `dim_cf`, `dim_rf` are empty, or all three are non-empty. Partial set = parse error.


### CSV Format Taxonomy

**Pattern 1 — Flat Entity:** One file, one row per entity. Compound value objects flattened with prefixes. Good for: Stadium.

**Pattern 2 — Command-per-File:** Each CSV file maps to one command type. Multiple files linked by `external_id`. Good for: entities with temporal periods (Team, Player). Example: `teams.csv` → `RegisterTeam`, `team_identities.csv` → `AddTeamIdentityPeriod`.

### Libraries

| Library | Purpose |
|---|---|
| `CsvHelper` | CSV parsing. All parsers use `ClassMap<TDto>` and standard config. |
| `System.Threading.Channels` | SSE producer/consumer pipeline. Bounded channel (capacity 1000). In-box. |
| `System.Net.Http.Json` | JSON deserialization from external API responses. In-box. |
| `IHttpClientFactory` + typed clients | External API calls (MLB Stats API, Retrosheet HTTP). One typed client per source. |
| `Microsoft.Extensions.Http.Resilience` | Per-client retry + circuit-breaker via `AddResilienceHandler`. 3 retries, exponential backoff. |
| `System.Text.Json` | Serialize `ParametersJson`, `StepResults`, `ResolvedAction` to JSONB. |

### Invariants Summary

| Aggregate | Invariant |
|---|---|
| `ImportJob` | `TotalRows > 0` |
| `ImportJob` | `SucceededRows + FailedRows <= TotalRows` |
| `ImportJob` | `MarkResolving()` only valid when `AllOrNothing = true` |
| `ImportJob` | Status one-way: `Pending → [Resolving →] Processing → Completed\|Failed`, `Resolving → ResolutionFailed` |
| `ImportRow` | `ExternalId` non-empty |
| `ImportRow` | `RawPayload` non-empty |
| `ImportRow` | `(ImportJobId, ExternalId)` unique within a job |
| `ImportRow` | Status one-way except `Failed → Pending` (retry) |
| `ImportScriptRun` | `CurrentStepIndex` only advances |
| `ImportScriptRun` | `TotalItems` can only increase, never decrease |
| `ImportScriptRun` | Status one-way: `Pending → Running → Completed\|Failed\|Cancelled` |
| Processing order | Rows at priority N blocked while rows at priority < N are `Pending` or `Processing` |

### Open Questions

| Question | Recommendation |
|---|---|
| `UpdateExisting` conflict mode requires update RPCs on target services. Which services expose them? | Defer. Build `UpdateExisting` support in each pipeline only when the target service exposes an update command. The mode is accepted in the API; pipelines that don't implement it fall back to `SkipExisting` + log warning. |
| Per-item row tracking for script runs? | Deferred. `ImportScriptRun` tracks aggregate counters only. If per-item history is needed, add `import_script_run_items` table modelled after `import_rows`. |
| Auth mechanism? | Deferred — match whatever the other services adopt. |
| Retry backoff for `ImportPollingWorker`? | Start with immediate retry; add exponential backoff if noisy failures emerge. |
| Should `ResolutionFailed` jobs be retryable? | No — re-upload a corrected CSV as a new job. `RetryFailedRows` is not applicable to `ResolutionFailed`. |
| Pagination strategy for `GetImportJobRows`? | Start with offset; switch to cursor if jobs exceed ~10k rows. |
| External API base URLs and keys? | `appsettings.json → ExternalApis:MlbStatsApi:BaseUrl` etc. Injected into typed `HttpClient` registrations. Never hardcoded in step implementations. |
| Should script runs enforce at most one concurrent run per script? | Yes — already enforced by the runner: `HasRunningRunAsync(scriptId)` guard skips a pending run if one is already `Running` for that script. |
