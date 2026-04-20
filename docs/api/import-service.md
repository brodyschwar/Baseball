# Import Service API

**Local port (Docker):** `localhost:5067`
**Protocol:** HTTP/1.1 only — no gRPC, no JSON transcoding layer.

Administrative data-ingestion service. Accepts CSV file uploads and runs automated import scripts that seed reference data by calling the authoritative reference-service gRPC commands. All business-rule validation is delegated to the target services — ImportService is a translator and orchestrator.

**Out of scope:** live game data, roster updates, any data that is not reference data.

---

## Common conventions

### Authentication

Write endpoints (`POST`) require a valid bearer token in the `Authorization` header. Read and stream endpoints have no auth requirement.

### Error responses

| HTTP status | Meaning |
|---|---|
| `400` | Validation failure — missing field, bad enum value, CSV parse error |
| `404` | Entity not found |
| `409` | Conflict — duplicate or incompatible state |
| `422` | Unprocessable — action failed after passing validation (e.g. target service rejected the command) |
| `500` | Unexpected server error |

Validation errors (`400`) return a structured body:
```json
{
  "errors": [
    { "field": "EntityType", "message": "entityType is required." }
  ]
}
```

All other errors return:
```json
{ "error": "Human-readable description." }
```

### Enums

All enum parameters and fields are **case-insensitive strings**. Integer values are not accepted.

#### `EntityType`
`League` · `Conference` · `Division` · `Team` · `Stadium` · `Season` · `TeamSeason` · `ScheduledGame`

#### `ImportSource`
`Retrosheet` · `MlbStatsApi`

#### `ConflictMode`

| Value | Behaviour |
|---|---|
| `SkipExisting` | Call `GetByExternalId`. If found → skip (counts as succeeded). *Default.* |
| `UpdateExisting` | Call `GetByExternalId`. If found → update. Falls back to `SkipExisting` if the pipeline has no update path. |
| `FailOnConflict` | Call `GetByExternalId`. If found → fail the item. |
| `Blind` | Skip the existence check entirely. Fastest; relies on target-service idempotency. |

#### `FailureMode`

| Value | Behaviour |
|---|---|
| `ContinueOnError` | Failed items are recorded; processing continues. *Default.* |
| `StopOnFirstFailure` | Any failure immediately halts the job/run. Remaining items stay `Pending`. |

#### `ImportJobStatus`
`Pending` · `Resolving` · `ResolutionFailed` · `Processing` · `Completed` · `Failed`

#### `ImportRowStatus`
`Pending` · `Resolving` · `Processing` · `Succeeded` · `Failed`

#### `ImportScriptRunStatus`
`Pending` · `Running` · `Completed` · `Failed` · `Cancelled`

### Pagination

Paginated responses use `page` (1-based, default `1`) and `pageSize` (1–200, default varies). The response envelope is:

```json
{
  "items": [ /* ... */ ],
  "totalCount": 142,
  "page": 1,
  "pageSize": 50
}
```

---

## CSV Import

### `POST /import/jobs` — Upload CSV

Parses the CSV, creates an `ImportJob`, and stages all rows. Returns immediately — processing is asynchronous via the polling worker.

**Auth required.**

**Request:** `multipart/form-data`

| Field | Type | Required | Default | Notes |
|---|---|---|---|---|
| `file` | file | Yes | — | Must be `text/csv`, `application/csv`, or `text/plain`. |
| `entityType` | string | Yes | — | `EntityType` enum. |
| `source` | string | Yes | — | `ImportSource` enum. |
| `conflictMode` | string | No | `SkipExisting` | `ConflictMode` enum. |
| `failureMode` | string | No | `ContinueOnError` | `FailureMode` enum. |
| `allOrNothing` | bool | No | `false` | Run full resolve pass before any writes. If any row fails resolution, the entire job is aborted before touching the target service. |

**Response `200`:**
```json
{ "importJobId": "3fa85f64-5717-4562-b3fc-2c963f66afa6" }
```

---

### `GET /import/jobs/{id}` — Get job status

**Response `200`:**
```json
{
  "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "fileName": "leagues.csv",
  "entityType": "League",
  "source": "Retrosheet",
  "conflictMode": "SkipExisting",
  "failureMode": "ContinueOnError",
  "status": "Completed",
  "allOrNothing": false,
  "totalRows": 4,
  "succeededRows": 4,
  "failedRows": 0,
  "createdAt": "2024-04-05T18:00:00Z",
  "completedAt": "2024-04-05T18:00:03Z"
}
```

---

### `GET /import/jobs/{id}/rows` — List rows

**Query parameters:**

| Param | Type | Default | Notes |
|---|---|---|---|
| `status` | string | — | Filter by `ImportRowStatus`. Omit to return all. |
| `page` | int | `1` | |
| `pageSize` | int | `50` | Max `200`. |

**Response `200`:** `PagedResult` of row objects.
```json
{
  "items": [
    {
      "id": "...",
      "importJobId": "...",
      "entityType": "League",
      "source": "Retrosheet",
      "externalId": "NL",
      "resolvedAction": null,
      "status": "Succeeded",
      "errorMessage": null,
      "processedAt": "2024-04-05T18:00:02Z"
    }
  ],
  "totalCount": 4,
  "page": 1,
  "pageSize": 50
}
```

`resolvedAction` is a serialized JSON string set only during the `AllOrNothing` resolve pass; `null` in normal mode.

---

### `POST /import/jobs/{id}/retry` — Retry failed rows

Resets all `Failed` rows to `Pending` so the polling worker will reprocess them. Only applicable to jobs in `Failed` status — not `ResolutionFailed`.

**Auth required.**

**Response `204`:** No content.

---

## Import Scripts

Scripts are named, parameterised sequences of steps defined in code (not stored in the database). Adding a new script is a code deployment.

### `GET /import/scripts` — List scripts

Returns all registered scripts with their parameter descriptors.

**Response `200`:**
```json
[
  {
    "id": "slow-counter",
    "name": "Slow Counter (Test)",
    "description": "Simulates a multi-step import with configurable item count, delay, and failure rate.",
    "entityTypes": [],
    "supportedSources": [],
    "parameters": [
      {
        "name": "itemCount",
        "type": "Integer",
        "required": true,
        "description": "Number of fake items to process.",
        "defaultValue": "20"
      }
    ]
  }
]
```

---

### `GET /import/scripts/{scriptId}` — Get one script

**Response `200`:** Single script object (same shape as above).

**Response `404`:** Script ID not registered.

---

## Script Runs

### `POST /import/scripts/{scriptId}/runs` — Invoke script

Creates a `Pending` run record. The script runner background service picks it up asynchronously. Only one run per script executes at a time — additional invocations queue as `Pending`.

**Auth required.**

**Request body:**
```json
{
  "parameters": {
    "itemCount": "30",
    "delayMs": "500",
    "failEvery": "5"
  },
  "configuration": {
    "conflictMode": "SkipExisting",
    "failureMode": "ContinueOnError"
  }
}
```

`parameters` defaults to `{}` if omitted. `configuration` fields default to `SkipExisting` / `ContinueOnError` if omitted. All parameter values are strings regardless of the declared `ParameterType` — the script performs type conversion internally.

**Response `200`:**
```json
{ "runId": "3fa85f64-5717-4562-b3fc-2c963f66afa6" }
```

---

### `GET /import/scripts/runs` — List runs

**Query parameters:**

| Param | Type | Default | Notes |
|---|---|---|---|
| `scriptId` | string | — | Filter by script slug. |
| `status` | string | — | Filter by `ImportScriptRunStatus`. |
| `page` | int | `1` | |
| `pageSize` | int | `50` | Max `200`. |

**Response `200`:** `PagedResult` of run objects (same shape as the get-one response below).

---

### `GET /import/scripts/runs/{runId}` — Get run

**Response `200`:**
```json
{
  "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "scriptId": "slow-counter",
  "scriptName": "Slow Counter (Test)",
  "parametersJson": "{\"itemCount\":\"10\",\"delayMs\":\"200\"}",
  "conflictMode": "SkipExisting",
  "failureMode": "ContinueOnError",
  "status": "Completed",
  "totalItems": 10,
  "processedItems": 10,
  "succeededItems": 9,
  "failedItems": 1,
  "currentStepIndex": 1,
  "stepResults": [
    {
      "stepIndex": 0,
      "stepName": "PrepareItems",
      "status": "Completed",
      "itemsProduced": 0,
      "succeeded": 0,
      "failed": 0,
      "errorMessage": null,
      "startedAt": "2024-04-05T18:00:00Z",
      "completedAt": "2024-04-05T18:00:01Z"
    },
    {
      "stepIndex": 1,
      "stepName": "ProcessItems",
      "status": "Completed",
      "itemsProduced": 10,
      "succeeded": 9,
      "failed": 1,
      "errorMessage": null,
      "startedAt": "2024-04-05T18:00:01Z",
      "completedAt": "2024-04-05T18:00:03Z"
    }
  ],
  "errorMessage": null,
  "summary": "9 succeeded, 1 failed across 2 steps in 3s",
  "createdAt": "2024-04-05T18:00:00Z",
  "startedAt": "2024-04-05T18:00:00Z",
  "completedAt": "2024-04-05T18:00:03Z",
  "itemsClearedAt": null
}
```

`totalItems` is `null` until the first step calls `SetTotal`. `currentStepIndex` is `-1` before execution starts. `summary` is `null` until the run reaches a terminal state. `itemsClearedAt` is `null` if per-item history is present; set to a timestamp after `DELETE /runs/{runId}/items` is called.

---

### `POST /import/scripts/runs/{runId}/cancel` — Cancel run

Requests cancellation of a running script. The runner honours the cancellation between step boundaries.

**Auth required.**

**Response `204`:** No content.

---

### `GET /import/scripts/runs/{runId}/items` — List per-item history

Returns the per-item outcome rows written during script execution. Useful for diagnosing which specific items failed and why after a run completes.

**Query parameters:**

| Param | Type | Default | Notes |
|---|---|---|---|
| `succeeded` | bool | — | Filter by outcome. `false` = failures only, `true` = successes only. Omit to return all. |
| `stepIndex` | int | — | Scope to a single step. Omit to return items across all steps. |
| `page` | int | `1` | |
| `pageSize` | int | `50` | Max `200`. |

**Response `200`:** `PagedResult` of item objects.
```json
{
  "items": [
    {
      "id": "a1b2c3d4-...",
      "stepIndex": 1,
      "externalId": "671096",
      "succeeded": false,
      "errorMessage": "RegisterPlayer failed — INVALID_ARGUMENT: DateOfBirth must be in the past",
      "occurredAt": "2024-04-05T18:00:02Z"
    }
  ],
  "totalCount": 1,
  "page": 1,
  "pageSize": 50
}
```

`externalId` is the source-system identifier supplied by the step (e.g. MLB Stats API player ID, Retrosheet park ID). `null` for steps that don't track items by external ID.

Returns `200` with an empty page even if item history has been cleared — check `itemsClearedAt` on the run to distinguish "no failures" from "items were pruned".

**Response `404`:** Run not found.

---

### `DELETE /import/scripts/runs/{runId}/items` — Clear per-item history

Bulk-deletes item rows for the run to reclaim storage once the data is no longer needed for diagnosis. Sets `itemsClearedAt` on the run.

**Query parameters:**

| Param | Type | Default | Notes |
|---|---|---|---|
| `succeeded` | bool | — | Delete only items with this outcome. Omit to delete all items for the run. |

| Request | Effect |
|---|---|
| `DELETE /runs/{id}/items` | Deletes all item rows for this run |
| `DELETE /runs/{id}/items?succeeded=true` | Deletes only successful items; failures remain queryable |
| `DELETE /runs/{id}/items?succeeded=false` | Deletes only failed items |

**Response `204`:** No content.

**Response `404`:** Run not found.

---

### `GET /import/scripts/runs/{runId}/stream` — SSE event stream

Streams real-time progress events for a script run.

- **No auth required.**
- **Content-Type:** `text/event-stream`
- **Cache-Control:** `no-cache`

If the run has **already completed** when the client connects, a single synthetic terminal event is written immediately and the stream closes. If the run is `Pending` but not yet picked up by the runner, the response contains only a `retry: 2000` directive — the SSE client will reconnect automatically.

#### Event types

**`progress`** — emitted after each item is recorded.
```
event: progress
data: {"processedItems":4,"totalItems":10,"succeededItems":4,"failedItems":0,"currentStep":"ProcessItems"}
```
`totalItems` is `null` until scope is known. `currentStep` is `null` before any step begins.

**`step-started`** — emitted when a step begins executing.
```
event: step-started
data: {"stepName":"ProcessItems","stepIndex":1}
```

**`step-completed`** — emitted when a step finishes (success or failure).
```
event: step-completed
data: {"stepName":"PrepareItems","stepIndex":0,"succeeded":0,"failed":0,"durationMs":320}
```

**`message`** — free-text diagnostic message posted by a step.
```
event: message
data: {"text":"Preparing 10 fake item(s) with 200 ms delay each."}
```

**`item-failed`** — emitted immediately when a single item fails. Carries the source-system identifier and error reason. Fired before the corresponding `progress` event so the failure detail arrives as early as possible.
```
event: item-failed
data: {"stepIndex":1,"externalId":"671096","errorMessage":"RegisterPlayer failed — INVALID_ARGUMENT: DateOfBirth must be in the past"}
```
`externalId` is `null` for steps that don't track items by external ID.

**`completed`** — terminal event; run finished successfully.
```
event: completed
data: {"status":"Completed","succeededItems":10,"failedItems":0,"durationMs":2340}
```

**`failed`** — terminal event; run failed or was cancelled.
```
event: failed
data: {"errorMessage":"Step 'ProcessItems' threw: Connection refused."}
```

---

## Registered scripts

### `slow-counter` — Slow Counter (Test)

Two-step test script. No external calls. Safe to run at any time.

| Parameter | Type | Required | Default | Description |
|---|---|---|---|---|
| `itemCount` | Integer | Yes | `20` | Number of fake items to process. |
| `delayMs` | Integer | No | `200` | Milliseconds to sleep between each item. `0` = maximum speed. |
| `failEvery` | Integer | No | `0` | If > 0, every Nth item is recorded as a failure. `0` = all succeed. |

**Example invocation:**
```bash
# Invoke
curl -s -X POST http://localhost:5067/import/scripts/slow-counter/runs \
  -H "Content-Type: application/json" \
  -d '{"parameters":{"itemCount":"10","delayMs":"500","failEvery":"3"}}'
# → {"runId":"<guid>"}

# Stream
curl -N http://localhost:5067/import/scripts/runs/<guid>/stream
```
