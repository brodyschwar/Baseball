# Import Scripts — Design Plan (SUPERSEDED)

> This document has been superseded. The Import Scripts design — along with a ground-up redesign of the full ImportService ETL pipeline — is now integrated into `ImportService/CLAUDE.md`. Do not use this file as a reference.

---

## Overview

Import Scripts are named, parameterized, API-driven automation programs that seed reference data from external sources (MLB Stats API, Retrosheet HTTP APIs, etc.) without requiring a manually uploaded CSV. A script is a **definition**; a **run** is an execution instance of that script with specific parameters and configuration.

This feature extends `ImportService` — it is **not** a new service. It operates alongside the existing CSV import machinery (`ImportJob` / `ImportRow`). Import Script runs have their own execution path rather than routing through `ImportPollingWorker`, because the composability and progress-streaming requirements do not fit the simple batch-polling model.

---

## Design Goals

| Goal | Notes |
|---|---|
| Named, documented scripts | Scripts are catalogued; users can discover and describe what each script does. |
| Parameterized invocation | Scripts accept typed parameters (e.g., `year`, `leagueId`). Parameters are validated before execution begins. |
| Configurable conflict handling | Per-run conflict mode: `Blind`, `SkipExisting`, `UpdateExisting`, `FailOnConflict`. |
| Configurable failure handling | Per-run failure mode: `StopOnFirstFailure`, `ContinueOnError`. |
| Live progress via SSE | Clients subscribe to a run's event stream for real-time progress updates. |
| Composable multi-step scripts | A script can chain steps — step 2 can consume data produced by step 1 (e.g., fetch game IDs, then fetch pitch data for each game). |
| Run history | All runs are persisted. Status, progress, and step-level results are queryable after completion. |
| Blind / first-seed mode | `ConflictMode.Blind` omits existence checks entirely — no overhead on first seed. |

---

## Relationship to Existing Import Machinery

| | CSV Import Jobs | Import Scripts |
|---|---|---|
| Intake | File upload (multipart POST) | Triggered via POST with parameters |
| Data source | `ICsvParser<TRowDto>` | `IScriptStep` implementations calling external APIs |
| Row tracking | `ImportRow` aggregate (one per CSV row) | `ImportScriptRunItem` (one per fetched entity); optional |
| Worker | `ImportPollingWorker` (background) | `ImportScriptRunner` (foreground execution per run, or dedicated worker) |
| Progress | Derived from `SucceededRows + FailedRows` counters | Live SSE events + persisted `ImportScriptRun` counters |
| Conflict handling | Hardcoded per-importer (always `SkipExisting`) | Configurable per-run via `ConflictMode` |
| Multi-step | Not supported | Core feature |

CSV imports remain unchanged. Import Scripts are additive.

---

## New Domain Concepts

### Aggregate: `ImportScript`

The **definition** of a script. Immutable after creation. Registered at startup by scanning `IImportScript` implementations — not stored in the database. Think of this as a "recipe" descriptor.

```
ImportScript
├── Id                    (ImportScriptId — stable string slug, e.g. "mlb-stadiums-2024")
├── Name                  (string — human label, e.g. "MLB Stadiums (MLB Stats API)")
├── Description           (string — what it fetches, caveats, expected run time)
├── EntityTypes           (IReadOnlyList<EntityType> — primary entities produced)
├── SupportedSources      (IReadOnlyList<ImportSource>)
├── ParameterDescriptors  (IReadOnlyList<ParameterDescriptor>)
└── Steps                 (IReadOnlyList<ScriptStepDescriptor> — ordered, for display only)
```

`ParameterDescriptor`:
```
ParameterDescriptor
├── Name        (string — e.g. "year")
├── Type        (ParameterType enum: Integer, String, Date, Boolean)
├── Required    (bool)
├── Description (string)
└── DefaultValue (string? — serialized)
```

`ImportScript` is **not persisted in the database**. It is registered in DI by implementation class. The set of available scripts is read from DI at runtime. This means adding a script is a code deployment, not a data migration.

---

### Aggregate: `ImportScriptRun`

The **execution instance** of a script invocation. Persisted. One row per run.

```
ImportScriptRun (AggregateRoot<ImportScriptRunId>)
├── ScriptId          (string — slug matching ImportScript.Id)
├── ScriptName        (string — denormalized from script at creation time)
├── Parameters        (IReadOnlyDictionary<string, string> — serialized to JSONB)
├── Configuration     (RunConfiguration — value object, see below)
├── Status            (ImportScriptRunStatus enum)
├── TotalItems        (int? — null until first step populates count)
├── ProcessedItems    (int)
├── SucceededItems    (int)
├── FailedItems       (int)
├── CurrentStepIndex  (int — 0-based; -1 = not started)
├── StepResults       (IReadOnlyList<StepRunResult> — child value object list)
├── ErrorMessage      (string? — set on terminal failure)
├── CreatedAt         (DateTimeOffset)
├── StartedAt         (DateTimeOffset?)
└── CompletedAt       (DateTimeOffset?)
```

**`RunConfiguration` value object:**
```
RunConfiguration
├── ConflictMode   (ConflictMode enum)
├── FailureMode    (FailureMode enum)
└── AllOrNothing   (bool)
```

**`ImportScriptRunStatus` enum:** `Pending`, `Running`, `Completed`, `Failed`, `Cancelled`.

- `Pending` — created, not yet started (queued for background execution).
- `Running` — actively executing.
- `Completed` — all steps finished; `FailedItems` may be > 0 if `FailureMode = ContinueOnError`.
- `Failed` — script-level failure (step threw, parameter validation failed, or `StopOnFirstFailure` triggered).
- `Cancelled` — user requested cancellation mid-run.

**`StepRunResult` child value object** (persisted as JSONB array inside the run record):
```
StepRunResult
├── StepName       (string)
├── StartedAt      (DateTimeOffset)
├── CompletedAt    (DateTimeOffset?)
├── Status         (StepStatus enum: Running, Completed, Failed, Skipped)
├── ItemsProduced  (int — entities fetched/generated by this step)
├── Succeeded      (int)
├── Failed         (int)
└── ErrorMessage   (string?)
```

**Factory:** `ImportScriptRun.Create(scriptId, scriptName, parameters, configuration)` — validates fields, raises `ImportScriptRunCreated`.

**Mutating methods:**

| Method | Notes |
|---|---|
| `MarkStarted(startedAt)` | `Pending → Running`. Sets `StartedAt`. Raises `ImportScriptRunStarted`. |
| `BeginStep(stepIndex, stepName, startedAt)` | Updates `CurrentStepIndex`. Appends a `Running` `StepRunResult`. |
| `RecordItemOutcome(succeeded: bool)` | Increments `ProcessedItems` + `SucceededItems` or `FailedItems`. Does not auto-complete the run — run completion is explicit. |
| `SetTotalItems(count)` | Sets `TotalItems` once the first step determines the scope. Can be updated mid-run as later steps add more items. |
| `CompleteStep(stepIndex, completedAt, status, errorMessage?)` | Updates the matching `StepRunResult` to terminal status. |
| `MarkCompleted(completedAt)` | `Running → Completed`. Sets `CompletedAt`. Raises `ImportScriptRunCompleted`. |
| `MarkFailed(errorMessage, completedAt)` | `Running → Failed`. Raises `ImportScriptRunFailed`. |
| `MarkCancelled(completedAt)` | `Running → Cancelled`. Raises `ImportScriptRunCancelled`. |

---

### Conflict Modes

Conflict handling is configured per-run, not per-script. The importer implementation must support the configured mode.

| Mode | Behaviour |
|---|---|
| `Blind` | No existence check. Issue the create command directly. The target service's own idempotency (e.g., `ALREADY_EXISTS` gRPC status) is the only safety net. Best for first-seed runs — zero extra round-trips. |
| `SkipExisting` | Call `GetBy<ExternalId>` first. If entity found, skip (count as succeeded). If not found, create. This is the current default behaviour in `IEntityImporter.ImportAsync`. |
| `UpdateExisting` | Call `GetBy<ExternalId>` first. If found, issue the corresponding update command. If not found, create. Requires each importer to implement an `UpdateAsync` path. |
| `FailOnConflict` | Call `GetBy<ExternalId>` first. If found, mark the item as failed with a conflict message. Forces manual review of duplicates. |

`ConflictMode` is passed into the execution context and the importer reads it to decide its strategy. Importers that do not implement `UpdateExisting` fall back to `SkipExisting` and log a warning.

---

### Failure Modes

| Mode | Behaviour |
|---|---|
| `StopOnFirstFailure` | Any item failure immediately transitions the run to `Failed` and cancels remaining steps. |
| `ContinueOnError` | Failed items are recorded; execution continues. Run completes with `Status = Completed` even if `FailedItems > 0`. |

`AllOrNothing` works the same as in CSV imports: a pre-flight validation pass runs before any writes. If any item fails validation, the run is moved to `Failed` without having written anything.

---

## Step Model (Composability)

A script is a **linear sequence of steps**. Each step receives a shared `ScriptExecutionContext` and may read from and write to it. This allows step 2 to consume data produced by step 1.

```csharp
/// <summary>
/// One unit of work within an ImportScript.
/// Steps are executed in declared order. Each step reads from and writes to
/// the shared ScriptExecutionContext.
/// </summary>
public interface IScriptStep
{
    string Name { get; }

    /// <summary>
    /// Execute this step. Report progress via context.Progress.
    /// Write produced entity IDs or intermediate data to context.Bag.
    /// </summary>
    Task ExecuteAsync(ScriptExecutionContext context, CancellationToken ct);
}
```

`ScriptExecutionContext`:
```csharp
public sealed class ScriptExecutionContext
{
    /// Run-level identity and config
    public ImportScriptRunId RunId { get; }
    public IReadOnlyDictionary<string, string> Parameters { get; }
    public RunConfiguration Configuration { get; }

    /// Shared data bag — type-safe by convention (step names as keys)
    public ScriptDataBag Bag { get; }

    /// Progress reporter — writes SSE events + updates run counters
    public IRunProgressReporter Progress { get; }

    /// Cancellation source — checked by steps; also set by MarkCancelled()
    public CancellationToken CancellationToken { get; }
}
```

`ScriptDataBag` is a `Dictionary<string, object>` with typed get/set helpers:
```csharp
public class ScriptDataBag
{
    public void Set<T>(string key, T value);
    public T Get<T>(string key);
    public bool TryGet<T>(string key, out T value);
}
```

**Example — Multi-source game import:**

```
Script: "Import 2024 Season Games + Pitch Data"

Step 1: FetchScheduledGamesStep
  → calls SeasonService HTTP API
  → produces List<GameExternalId>
  → writes to Bag["game_ids"]
  → reports: TotalItems = N; imports N games

Step 2: FetchPitchDataStep
  → reads Bag["game_ids"]
  → for each game, calls PitchDataApi
  → imports pitch-level rows into a future PitchService
  → reports progress incrementally
```

Each step is independently nameable and status-tracked in `StepRunResult`. If step 1 fails in `StopOnFirstFailure` mode, step 2 is skipped (status = `Skipped`).

---

## `IRunProgressReporter` (Application abstraction)

The progress reporter bridges the executing step and the SSE channel + database.

```csharp
public interface IRunProgressReporter
{
    /// Update total expected items (may be called multiple times to extend scope)
    ValueTask SetTotalAsync(int total, CancellationToken ct);

    /// Record a single item outcome and broadcast a progress event
    ValueTask RecordItemAsync(bool succeeded, string? errorMessage, CancellationToken ct);

    /// Broadcast an arbitrary status message (e.g., "Fetching page 3 of 12...")
    ValueTask PostMessageAsync(string message, CancellationToken ct);
}
```

The implementation writes to a `Channel<ImportScriptProgressEvent>` that the SSE endpoint reads from. It also calls `ImportScriptRun.RecordItemOutcome` and persists the update on a configurable flush interval (every N items or every M seconds) to avoid a DB write per item.

---

## SSE Progress Streaming

### Endpoint

```
GET /import/scripts/runs/{runId}/stream
```

- `Content-Type: text/event-stream`
- `Cache-Control: no-cache`
- `Connection: keep-alive`
- No auth required (informational, same posture as GET endpoints)

### Event types

All events are JSON payloads in the `data:` field.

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

The SSE endpoint holds the `Channel<ImportScriptProgressEvent>` open until it receives a terminal event (`completed` or `failed`) or the client disconnects. Runs that have already completed before the client connects replay their final state as a single `completed` or `failed` event immediately.

### Implementation approach

```
InvokeScriptRunCommand handler:
  1. Create ImportScriptRun aggregate (Status = Pending)
  2. Create a Channel<ImportScriptProgressEvent> and register it in
     ImportScriptRunChannelRegistry (keyed by RunId)
  3. Enqueue the run for background execution (or execute inline in a Task.Run)
  4. Return RunId immediately

GET /stream endpoint:
  1. Look up the channel by RunId from ImportScriptRunChannelRegistry
  2. If run already completed, query the database and write a synthetic terminal event
  3. Otherwise, read from the channel via await foreach, write SSE events until terminal

ImportScriptRunner (background):
  1. Claim the run (Status → Running)
  2. Execute steps in order, writing to the channel via IRunProgressReporter
  3. On completion, write terminal event to channel, complete the channel
  4. Channel is removed from registry after the terminal event is consumed
```

`ImportScriptRunChannelRegistry` is a singleton-scoped `ConcurrentDictionary<ImportScriptRunId, Channel<ImportScriptProgressEvent>>`.

---

## `IImportScript` (Application abstraction)

The top-level script definition interface. Each script is a single class that implements this and declares its steps.

```csharp
public interface IImportScript
{
    string Id { get; }
    string Name { get; }
    string Description { get; }
    IReadOnlyList<EntityType> EntityTypes { get; }
    IReadOnlyList<ImportSource> SupportedSources { get; }
    IReadOnlyList<ParameterDescriptor> Parameters { get; }

    /// Ordered steps for this script
    IReadOnlyList<IScriptStep> BuildSteps(IServiceProvider scope);
}
```

Scripts are registered in DI and discovered by `IImportScriptRegistry`:

```csharp
public interface IImportScriptRegistry
{
    IReadOnlyList<IImportScript> All { get; }
    bool TryGet(string scriptId, out IImportScript script);
}
```

---

## `ImportScriptRunner` (Background Service)

A `BackgroundService` that dequeues pending runs and executes them. Structurally similar to `ImportPollingWorker` but operates at the run/step level.

```
loop:
  create DI scope
  GetNextPendingRunQuery → find oldest Pending ImportScriptRun
  if none: delay PollingIntervalSeconds, continue

  resolve IImportScript from IImportScriptRegistry
  if not found: MarkFailed("Script '{id}' is not registered in this version")

  validate parameters via IParameterValidator
  if invalid: MarkFailed(validation errors)

  if AllOrNothing: run validation pass (all steps call ValidateAsync only)

  MarkStarted
  for each step in script.BuildSteps(scope):
    BeginStep
    step.ExecuteAsync(context, ct)
    CompleteStep

    if FailureMode = StopOnFirstFailure and any item failed:
      MarkFailed; skip remaining steps; break

  MarkCompleted | MarkFailed
```

---

## Parameter Validation

Each `ParameterDescriptor` declares its type. The Application layer validates a `Dictionary<string, string>` against the script's descriptor list before execution.

```csharp
public interface IParameterValidator
{
    ErrorOr<IReadOnlyDictionary<string, object>> Validate(
        IReadOnlyList<ParameterDescriptor> descriptors,
        IReadOnlyDictionary<string, string> raw);
}
```

The returned `Dictionary<string, object>` has values coerced to their declared types (`int`, `string`, `DateOnly`, `bool`). Steps access parameters via `context.Parameters.Get<int>("year")` (reads the raw string) or via a typed accessor built from the coerced dictionary.

---

## Conflict-Mode-Aware Importers

Existing `IEntityImporter<TRowDto>` implementations have their conflict behaviour hardcoded (`SkipExisting` by default). Import Script steps use a richer interface:

```csharp
public interface IScriptEntityImporter<in TRowDto>
{
    EntityType EntityType { get; }

    Task<ImportResult> ValidateAsync(TRowDto row, CancellationToken ct);

    Task<ImportResult> ImportAsync(TRowDto row, ConflictMode conflictMode, CancellationToken ct);
}
```

`ImportAsync` switches on `conflictMode` internally:

```csharp
switch (conflictMode)
{
    case ConflictMode.Blind:
        return await IssueCreateCommandAsync(row, ct);

    case ConflictMode.SkipExisting:
        var existing = await GetByExternalIdAsync(row.ExternalId, ct);
        if (existing is not null) return ImportResult.Success();
        return await IssueCreateCommandAsync(row, ct);

    case ConflictMode.UpdateExisting:
        var existing = await GetByExternalIdAsync(row.ExternalId, ct);
        return existing is not null
            ? await IssueUpdateCommandAsync(existing.Id, row, ct)
            : await IssueCreateCommandAsync(row, ct);

    case ConflictMode.FailOnConflict:
        var existing = await GetByExternalIdAsync(row.ExternalId, ct);
        if (existing is not null)
            return ImportResult.Failure($"Conflict: entity with external ID '{row.ExternalId}' already exists.");
        return await IssueCreateCommandAsync(row, ct);
}
```

Importers that do not implement `UpdateExisting` override it to return `ImportResult.Failure("UpdateExisting not supported for this entity type")`.

---

## HTTP Endpoints

All run endpoints live under `/import/scripts`.

| Method | Path | Description |
|---|---|---|
| `GET` | `/import/scripts` | List all registered scripts with their descriptors. No auth. |
| `GET` | `/import/scripts/{scriptId}` | Describe a single script (parameters, steps, entity types). No auth. |
| `POST` | `/import/scripts/{scriptId}/runs` | Invoke a script. Body: `{ parameters, configuration }`. Returns `{ runId }`. Auth required. |
| `GET` | `/import/scripts/runs` | List all runs (paginated). Query: `scriptId?`, `status?`, `page`, `pageSize`. No auth. |
| `GET` | `/import/scripts/runs/{runId}` | Run detail: status, counters, step results. No auth. |
| `GET` | `/import/scripts/runs/{runId}/stream` | SSE event stream for live progress. No auth. |
| `POST` | `/import/scripts/runs/{runId}/cancel` | Request cancellation of a running run. Auth required. |

---

## Libraries

| Library | Purpose | Notes |
|---|---|---|
| `System.Threading.Channels` | SSE producer/consumer pipeline | In-box, no extra package. Bounded channel (`capacity: 1000`) to apply backpressure if the client is slow. |
| `System.Net.Http.Json` | JSON deserialization from external API responses | In-box in .NET 10. Use `HttpClient.GetFromJsonAsync<T>()`. |
| `HttpClient` + named clients | Call external APIs (MLB Stats API, Retrosheet HTTP endpoints) | Register as typed clients in DI via `IHttpClientFactory`. No Refit — the external APIs in scope are simple enough that hand-written typed clients are clearer and avoid the reflection overhead. |
| `System.Text.Json` | Serialize `Parameters` dict to JSONB | Already in use elsewhere. |
| `Polly` (via `Microsoft.Extensions.Http.Resilience`) | Retry + circuit-breaker for external API calls | Configure per-client policies (3 retries with exponential backoff for transient HTTP errors). This is the .NET 10-idiomatic approach via `AddResilienceHandler`. |
| SSE framing | Inline, ~10 lines | No package needed. `response.ContentType = "text/event-stream"`. Write `$"event: {type}\ndata: {json}\n\n"`. Flush after each event with `await response.Body.FlushAsync()`. |

No SignalR. No third-party SSE library. No MassTransit. No in-memory message bus.

---

## Domain Events

Same pattern as existing service — raised on aggregates, not published to Kafka/outbox.

| Event | Aggregate | Discriminator |
|---|---|---|
| `ImportScriptRunCreated` | ImportScriptRun | `import.script-run-created` |
| `ImportScriptRunStarted` | ImportScriptRun | `import.script-run-started` |
| `ImportScriptRunCompleted` | ImportScriptRun | `import.script-run-completed` |
| `ImportScriptRunFailed` | ImportScriptRun | `import.script-run-failed` |
| `ImportScriptRunCancelled` | ImportScriptRun | `import.script-run-cancelled` |

---

## Persistence

One new table. `StepResults` and `Parameters` are JSONB columns — no separate child tables.

```sql
import_script_runs (
    id                uuid        PRIMARY KEY,
    script_id         text        NOT NULL,       -- slug of the IImportScript implementation
    script_name       text        NOT NULL,       -- denormalized display name
    parameters        jsonb       NOT NULL,       -- { "year": "2024", ... }
    configuration     jsonb       NOT NULL,       -- { "conflictMode": "SkipExisting", ... }
    status            text        NOT NULL,       -- Pending|Running|Completed|Failed|Cancelled
    total_items       int,                        -- null until first step sets count
    processed_items   int         NOT NULL DEFAULT 0,
    succeeded_items   int         NOT NULL DEFAULT 0,
    failed_items      int         NOT NULL DEFAULT 0,
    current_step_index int        NOT NULL DEFAULT -1,
    step_results      jsonb       NOT NULL DEFAULT '[]',
    error_message     text,
    created_at        timestamptz NOT NULL,
    started_at        timestamptz,
    completed_at      timestamptz
)
```

**Indexes:**
- `(status, created_at)` — polling worker query.
- `(script_id, created_at DESC)` — list runs by script.

No `import_script_run_items` table in Phase 1. Item-level detail (which specific entities failed) is surfaced via the `error_message` on failed step results and the overall `FailedItems` count. If per-item logging is needed later, add an `import_script_run_items` table mirroring the `import_rows` structure.

---

## Project Layout Additions

```
ImportService/
├── Domain/
│   ├── ImportScriptRun/
│   │   ├── ImportScriptRun.cs
│   │   └── ImportScriptRunDomainErrors.cs
│   ├── ValueObjects/
│   │   └── ImportScriptRunId.cs
│   ├── Enums/
│   │   ├── ImportScriptRunStatus.cs
│   │   ├── ConflictMode.cs
│   │   ├── FailureMode.cs
│   │   └── StepStatus.cs
│   └── Events/
│       ├── ImportScriptRunCreated.cs
│       ├── ImportScriptRunStarted.cs
│       ├── ImportScriptRunCompleted.cs
│       ├── ImportScriptRunFailed.cs
│       └── ImportScriptRunCancelled.cs
├── Application/
│   ├── Abstractions/
│   │   ├── Repositories/
│   │   │   └── IImportScriptRunRepository.cs
│   │   └── Scripts/
│   │       ├── IImportScript.cs
│   │       ├── IImportScriptRegistry.cs
│   │       ├── IScriptStep.cs
│   │       ├── IScriptEntityImporter.cs
│   │       ├── IRunProgressReporter.cs
│   │       ├── IParameterValidator.cs
│   │       ├── ScriptExecutionContext.cs
│   │       ├── ScriptDataBag.cs
│   │       ├── ParameterDescriptor.cs
│   │       ├── RunConfiguration.cs
│   │       └── ImportScriptProgressEvent.cs
│   ├── Commands/
│   │   ├── InvokeImportScript/
│   │   │   ├── InvokeImportScriptCommand.cs
│   │   │   ├── InvokeImportScriptCommandHandler.cs
│   │   │   └── InvokeImportScriptValidator.cs
│   │   └── CancelImportScriptRun/
│   │       ├── CancelImportScriptRunCommand.cs
│   │       ├── CancelImportScriptRunCommandHandler.cs
│   │       └── CancelImportScriptRunValidator.cs
│   └── Queries/
│       ├── ListImportScripts/
│       │   ├── ListImportScriptsQuery.cs
│       │   └── ListImportScriptsQueryHandler.cs
│       ├── GetImportScriptRun/
│       │   ├── GetImportScriptRunQuery.cs
│       │   └── GetImportScriptRunQueryHandler.cs
│       └── ListImportScriptRuns/
│           ├── ListImportScriptRunsQuery.cs
│           └── ListImportScriptRunsQueryHandler.cs
├── Infrastructure/
│   ├── Persistence/
│   │   ├── PersistenceModels/
│   │   │   └── ImportScriptRunPersistenceModel.cs
│   │   ├── Configurations/
│   │   │   └── ImportScriptRunConfiguration.cs
│   │   └── Mappers/
│   │       ├── ImportScriptRunMapper.cs
│   │       └── ImportScriptRunRehydrator.cs
│   ├── Repositories/
│   │   └── ImportScriptRunRepository.cs
│   ├── Scripts/
│   │   ├── ImportScriptRegistry.cs       -- DI-resolved registry
│   │   ├── ImportScriptRunChannelRegistry.cs   -- SSE channel map
│   │   ├── RunProgressReporter.cs
│   │   ├── ParameterValidator.cs
│   │   ├── MlbStatsApi/                  -- typed HttpClient wrappers
│   │   │   └── MlbStatsApiClient.cs
│   │   ├── Retrosheet/
│   │   │   └── RetrosheetApiClient.cs
│   │   └── Definitions/                  -- IImportScript implementations
│   │       ├── MlbStadiumsScript.cs
│   │       ├── MlbTeamsScript.cs
│   │       └── (one file per script)
│   └── BackgroundServices/
│       └── ImportScriptRunner.cs
└── Presentation/
    └── Endpoints/
        ├── ImportScriptEndpoints.cs      -- GET /import/scripts, GET /import/scripts/{id}
        ├── ImportScriptRunEndpoints.cs   -- POST /runs, GET /runs, GET /runs/{id}
        └── ImportScriptStreamEndpoints.cs -- GET /runs/{id}/stream (SSE)
```

---

## Open Questions

| Question | Recommendation |
|---|---|
| Should script runs execute immediately (inline Task.Run) or be queued for the background worker? | Queue via DB + background worker. Immediate execution risks losing progress if the HTTP connection drops before the run starts. The Pending status + background poll is the proven pattern from `ImportPollingWorker`. |
| How many concurrent runs should execute simultaneously? | One at a time per script (prevent a script from running twice in parallel). Multiple different scripts may run concurrently. Enforce with a `(script_id, status = Running)` uniqueness check in the worker. |
| Should `UpdateExisting` be in Phase 1? | Defer. `SkipExisting`, `Blind`, and `FailOnConflict` are sufficient for seeding. `UpdateExisting` adds significant importer complexity and requires update RPCs that the reference services may not expose yet. |
| SSE reconnection — if the client disconnects mid-run, can it reconnect and resume? | Yes. The SSE endpoint polls the run's persisted state and replays from the latest known counters. The channel is best-effort; re-connecting after a disconnect gets a synthetic "catch-up" event with the current counters, then live events from the channel if the run is still active. |
| How are script parameter values surfaced in run history? | Stored as raw JSONB in `parameters`. The `GetImportScriptRun` response includes them. No redaction for Phase 1 (parameters are not expected to contain secrets). Add parameter masking when API keys are passed as parameters. |
| Where do external API base URLs and keys live? | `appsettings.json → ExternalApis:MlbStatsApi:BaseUrl`, etc. Injected into typed `HttpClient` registrations. Never hardcoded in step implementations. |
| Should `ImportScriptRun` link back to any `ImportJob` records it creates? | Not in Phase 1. Scripts that internally use the polling worker's `ImportRow` machinery would set a `SourceRunId` column on the rows, but initially scripts own their own execution — no `ImportRow` records are created by scripts. |
| Cancellation granularity — per-step or per-item? | Per-step. `CancellationToken` is passed to `step.ExecuteAsync`. The step checks it between items. Cancellation takes effect at the next item boundary within the current step. |
