# ImportService — Observability Improvement Plan

## Problem Statement

Script runs currently have a visibility gap: per-item failure detail is only available
in the SSE stream *during* the run. Once the stream closes the information is gone. The
`RecordItemAsync(bool succeeded, string? errorMessage, …)` signature accepts an error
message but the implementation silently discards it — only aggregate counters are flushed
to the database. This makes post-run diagnosis (e.g. "which players failed and why?")
impossible without rerunning the script.

The CSV import path (`ImportJob` / `ImportRow`) does not share this gap — every row
stores its `ErrorMessage` and is queryable via `GET /import/jobs/{id}/rows?status=Failed`
indefinitely. This plan brings script runs to the same standard, adds structured logging
throughout, and introduces a storage-management endpoint to prune item history when it
is no longer needed.

---

## Scope

| Area | Change |
|---|---|
| **Per-item persistence** | New `import_script_run_items` table + persistence model + EF migration |
| **Reporter interface** | `RecordItemAsync` gains an `externalId` parameter; reporter writes item rows |
| **SSE events** | New `item-failed` event type for real-time per-item failure visibility |
| **Query endpoint** | `GET /import/scripts/runs/{runId}/items` — paginated, filterable |
| **Clear endpoint** | `DELETE /import/scripts/runs/{runId}/items` — prune item rows to reclaim storage |
| **Structured logging** | Serilog wiring + enriched log calls in background workers |
| **Run summary** | Human-readable summary string persisted on run completion |

---

## Area 1 — Per-Item Persistence

### New table: `import_script_run_items`

Modelled after `import_rows`. One row per item processed by any script step.

```sql
import_script_run_items (
    id            uuid        PRIMARY KEY,
    run_id        uuid        NOT NULL REFERENCES import_script_runs(id),
    step_index    int         NOT NULL,
    external_id   text        NOT NULL,   -- source-system identifier (e.g. MLB player ID "671096")
    succeeded     boolean     NOT NULL,
    error_message text,                   -- null on success; populated on failure
    occurred_at   timestamptz NOT NULL
)
```

**Indexes:**

| Index | Purpose |
|---|---|
| `(run_id, succeeded, occurred_at)` | Filtered status queries — the primary read path |
| `(run_id, step_index)` | Step-scoped drilldown |

No foreign key from `import_script_run_items` to any reference-service entity — `external_id`
is an opaque string that means whatever the step author intended (MLB Stats API player ID,
Retrosheet park ID, etc.).

### Persistence model

```csharp
// Infrastructure/Persistence/PersistenceModels/ImportScriptRunItemPersistenceModel.cs
public sealed class ImportScriptRunItemPersistenceModel
{
    public Guid            Id            { get; set; }
    public Guid            RunId         { get; set; }
    public int             StepIndex     { get; set; }
    public string          ExternalId    { get; set; } = "";
    public bool            Succeeded     { get; set; }
    public string?         ErrorMessage  { get; set; }
    public DateTimeOffset  OccurredAt    { get; set; }
}
```

This is a **plain persistence model with no domain aggregate** — item rows are operational
facts, not domain objects. They have no state machine and raise no domain events. They are
written directly from `RunProgressReporter` via a scoped `IImportWriteDbContext`.

### EF configuration

```csharp
// Infrastructure/Persistence/Configurations/ImportScriptRunItemConfiguration.cs
builder.ToTable("import_script_run_items");
builder.HasKey(x => x.Id);
builder.HasIndex(x => new { x.RunId, x.Succeeded, x.OccurredAt });
builder.HasIndex(x => new { x.RunId, x.StepIndex });
```

---

## Area 2 — Updated `IRunProgressReporter` Interface

### Signature change

```csharp
// Current
ValueTask RecordItemAsync(bool succeeded, string? errorMessage, CancellationToken ct);

// Proposed
ValueTask RecordItemAsync(bool succeeded, string? externalId, string? errorMessage, CancellationToken ct);
```

`externalId` is the source-system identifier for the item being recorded. It is the same
value that was used for the conflict check (e.g. the MLB Stats API integer ID, Retrosheet
park ID). Passing `null` is allowed for steps that process items without a meaningful
external ID (e.g. `SlowCounterScript`).

### `RunProgressReporter` implementation changes

`RecordItemAsync` currently:
1. Calls `_run.RecordItemOutcome(succeeded)` (counter increment on aggregate)
2. Writes a `ProgressEvent` to the SSE channel
3. Flushes the aggregate to the DB on interval

After this change it additionally:

4. Creates an `ImportScriptRunItemPersistenceModel` and adds it to a local buffer
5. Emits an `ItemFailedEvent` to the SSE channel when `succeeded = false` (see Area 3)
6. Flushes the item buffer to `import_script_run_items` on the same interval as the
   aggregate flush (every 50 items or 10 seconds) — a single `AddRange` + `SaveChanges`
   call, not one write per item

The item buffer is a `List<ImportScriptRunItemPersistenceModel>` held in memory on
the reporter instance. It is flushed alongside the aggregate on each interval tick and
once more at run completion/failure/cancellation before the channel closes, ensuring no
items are lost.

### Step implementation updates

All three existing step implementations need `externalId` threaded through:

| Step | `externalId` value |
|---|---|
| `RegisterPlayersStep` | `player.Id.ToString()` (MLB Stats API integer ID) |
| `RegisterStadiumsStep` | `park.ParkId` (Retrosheet park ID string) |
| `SlowCounterScript.ProcessItemsStep` | `ids[i]` (the fake item ID already in scope) |

New steps should always supply a meaningful `externalId`. The convention is the same
value used for the `GetByExternalId` conflict check.

---

## Area 3 — SSE `item-failed` Event

Add one new event type to `ImportScriptProgressEvent`:

```csharp
// Application/Abstractions/Scripts/ImportScriptProgressEvent.cs

public sealed record ItemFailedEvent(
    ImportScriptRunId RunId,
    DateTimeOffset    OccurredAt,
    int               StepIndex,
    string?           ExternalId,
    string?           ErrorMessage
) : ImportScriptProgressEvent(RunId, "item-failed", OccurredAt);
```

`RunProgressReporter.RecordItemAsync` emits this event **immediately** (outside the DB
flush interval) when `succeeded = false`. The SSE stream will carry individual failure
reasons in real-time without waiting for the next batch flush.

The existing `ProgressEvent` still fires on every item (success or failure) for the
counter update. Clients watching the stream see two events per failed item: an
`item-failed` event with the detail, then a `progress` event with updated counters.

**Wire format example:**

```
event: item-failed
data: {"runId":"...","stepIndex":0,"externalId":"671096","errorMessage":"RegisterPlayer failed — INVALID_ARGUMENT: DateOfBirth must be in the past"}

event: progress
data: {"processedItems":145,"totalItems":1721,"succeededItems":142,"failedItems":3,"currentStep":"RegisterPlayers"}
```

---

## Area 4 — Query Endpoint

### New endpoint

```
GET /import/scripts/runs/{runId}/items
  ?succeeded=<bool>     (optional — omit to return all items)
  &stepIndex=<int>      (optional — scope to a single step)
  &page=<int>           (default: 1)
  &pageSize=<int>       (default: 50, max: 200)
```

Returns `PagedResult<ImportScriptRunItemDto>`.

### DTO

```csharp
public record ImportScriptRunItemDto(
    Guid            Id,
    int             StepIndex,
    string?         ExternalId,
    bool            Succeeded,
    string?         ErrorMessage,
    DateTimeOffset  OccurredAt
);
```

### Query handler

```
// Application/Queries/GetImportScriptRunItems/
GetImportScriptRunItemsQuery(RunId, Succeeded?, StepIndex?, Page, PageSize)
GetImportScriptRunItemsQueryHandler  →  IImportDbQueryContext
```

The handler queries `import_script_run_items` filtered by `run_id` and optional
`succeeded` / `step_index` predicates, ordered by `occurred_at ASC`, paged with
`Skip` / `Take`.

**Typical usage to diagnose failures:**
```
GET /import/scripts/runs/{runId}/items?succeeded=false
→ [ { "externalId": "671096", "errorMessage": "RegisterPlayer failed — ...", ... }, ... ]
```

---

## Area 5 — Clear Items Endpoint

Allows pruning of item rows for a run to reclaim storage once the data is no longer
needed for diagnosis.

### Endpoint

```
DELETE /import/scripts/runs/{runId}/items
  ?succeeded=<bool>   (optional — omit to delete all items for the run)
```

| Request | Effect |
|---|---|
| `DELETE /runs/{id}/items` | Deletes all item rows for this run |
| `DELETE /runs/{id}/items?succeeded=true` | Deletes only successful items; failures remain queryable |
| `DELETE /runs/{id}/items?succeeded=false` | Deletes only failed items |

Returns `204 No Content` on success. Returns `404 Not Found` if the run does not exist.

**No restriction on run status.** Items for a still-running run can be cleared (unusual
but not harmful). The reporter will continue writing new items after a partial clear.

### Command

```csharp
// Application/Commands/ClearScriptRunItems/
ClearScriptRunItemsCommand(RunId, Succeeded?)
ClearScriptRunItemsCommandHandler   →  IImportWriteDbContext
```

The handler issues a direct bulk `DELETE FROM import_script_run_items WHERE run_id = @runId
[AND succeeded = @succeeded]` via `ExecuteSqlRawAsync`. No aggregate mutation — clearing
items is a pure storage operation.

### `ItemsClearedAt` on the run aggregate

Add `ItemsClearedAt` (`DateTimeOffset?`) to `ImportScriptRun` and persist it on the
`import_script_runs` table. The command handler sets this after the bulk delete.

Surfaced in `ImportScriptRunDto` so clients know whether item history is available:

```csharp
public record ImportScriptRunDto(
    // … existing fields …
    DateTimeOffset? ItemsClearedAt   // null = items present (or never written); set = cleared
);
```

The `/items` endpoint still returns `200 OK` with an empty page after a clear — no
special status needed.

---

## Area 6 — Structured Logging with Serilog

### Package additions

```xml
<PackageReference Include="Serilog.AspNetCore" Version="8.0.3" />
<PackageReference Include="Serilog.Sinks.Console" Version="6.0.0" />
```

### `Program.cs` wiring

```csharp
builder.Host.UseSerilog((ctx, cfg) =>
    cfg.ReadFrom.Configuration(ctx.Configuration)
       .Enrich.FromLogContext()
       .WriteTo.Console(new JsonFormatter()));
```

JSON console output integrates with Docker log aggregation (`docker logs`,
Loki, Datadog, etc.) without extra configuration.

### `appsettings.json` log levels

```json
"Serilog": {
  "MinimumLevel": {
    "Default": "Information",
    "Override": {
      "Microsoft.AspNetCore": "Warning",
      "Microsoft.EntityFrameworkCore": "Warning"
    }
  }
}
```

### Enriched log calls in background workers

**`ImportScriptRunner`:**

| Event | Level | Structured properties |
|---|---|---|
| Run picked up | `Information` | `{RunId}`, `{ScriptId}` |
| Run started | `Information` | `{RunId}`, `{ScriptId}` |
| Step started | `Debug` | `{RunId}`, `{StepName}`, `{StepIndex}` |
| Step completed | `Information` | `{RunId}`, `{StepName}`, `{Succeeded}`, `{Failed}`, `{DurationMs}` |
| Step threw | `Error` | `{RunId}`, `{ScriptId}`, `{StepName}`, exception |
| Run completed | `Information` | `{RunId}`, `{ScriptId}`, `{Succeeded}`, `{Failed}`, `{DurationMs}` |
| Run failed | `Warning` | `{RunId}`, `{ScriptId}`, `{ErrorMessage}` |
| Orphan recovered | `Warning` | `{RunId}`, `{ScriptId}` |

**`ImportPollingWorker`:**

| Event | Level | Structured properties |
|---|---|---|
| Row failed | `Warning` | `{JobId}`, `{ExternalId}`, `{EntityType}`, `{ErrorMessage}` |
| Row succeeded | `Debug` | `{JobId}`, `{ExternalId}` |
| Job completed | `Information` | `{JobId}`, `{Succeeded}`, `{Failed}` |
| Job failed | `Warning` | `{JobId}`, `{Succeeded}`, `{Failed}` |

**`RunProgressReporter`:**

| Event | Level | Structured properties |
|---|---|---|
| Item failed | `Warning` | `{RunId}`, `{StepIndex}`, `{ExternalId}`, `{ErrorMessage}` |

---

## Area 7 — Run Summary String

Add a `Summary` field (`text`, nullable) to `ImportScriptRun` and the
`import_script_runs` table. Set by the runner immediately before `MarkCompleted` or
`MarkFailed`:

```
"1718 succeeded, 3 failed across 1 step in 47s"
"Failed after step 'RegisterPlayers' threw: Error connecting to subchannel."
```

Surfaced in `ImportScriptRunDto`. The run list endpoint (`GET /import/scripts/runs`)
includes `Summary` in the response, so the list view shows actionable status at a glance
without a follow-up `GET /runs/{id}` call.

---

## Implementation Order

Work is independent within each area once the migration and interface change land.

| # | Work item | Layer(s) touched |
|---|---|---|
| 1 | `import_script_run_items` table: persistence model, EF config, migration | Infrastructure |
| 2 | Update `IRunProgressReporter` signature; update `RunProgressReporter` to buffer and flush items | Application, Infrastructure |
| 3 | Thread `externalId` through `RegisterPlayersStep`, `RegisterStadiumsStep`, `ProcessItemsStep` | Infrastructure |
| 4 | `ItemFailedEvent` event record; emit from reporter | Application |
| 5 | `GetImportScriptRunItemsQuery` + handler + DTO | Application |
| 6 | `GET /import/scripts/runs/{runId}/items` endpoint | Presentation |
| 7 | `ClearScriptRunItemsCommand` + handler | Application |
| 8 | `ItemsClearedAt` on `ImportScriptRun` aggregate + persistence model + migration | Domain, Infrastructure |
| 9 | `DELETE /import/scripts/runs/{runId}/items` endpoint | Presentation |
| 10 | Serilog packages + `Program.cs` wiring + `appsettings.json` | Presentation, Infrastructure |
| 11 | Enriched log calls in `ImportScriptRunner` and `ImportPollingWorker` | Infrastructure |
| 12 | `Summary` field on aggregate + persistence + runner | Domain, Infrastructure |

Items 1–9 deliver the full per-item observability and storage-management surface.
Items 10–12 are independent and can be done in parallel or deferred to a second pass.

---

## Open Questions

| Question | Recommendation |
|---|---|
| Should `import_script_run_items` rows be deleted when the parent run is deleted? | Cascade delete via the foreign key. No separate cleanup command needed. |
| Should the `/items` endpoint return results for runs that had `ItemsClearedAt` set, or return a 410 Gone? | Return `200 OK` with an empty page. `ItemsClearedAt` in the run DTO tells the caller why. |
| Retention policy — auto-prune old item rows? | Out of scope for now. The clear endpoint gives manual control. Add an automated retention job (e.g. delete items older than 30 days) in a later pass if storage becomes a concern. |
| Should `ExternalId` be indexed for point lookups (`GET /items?externalId=671096`)? | Defer. The current use case is "show me all failed items for this run", not "find runs that touched this entity". Add an index on `external_id` if cross-run entity lookups are needed. |
| Should item rows capture the step *name* as well as the step index? | Index only; name is readable from `StepResults` on the run. Avoids denormalization. |
