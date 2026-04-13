# CLAUDE.md — Import Service

## Purpose

Administrative data-ingestion service. Accepts structured files (CSV in Phase 1, external API calls in Phase 2) and drives each row through a typed importer pipeline that calls the authoritative reference-service gRPC commands. This service is the **ingestion pipeline** described in the cross-service identity-resolution section of the root `CLAUDE.md` — it is how the reference data gets seeded.

Business rules and domain validation are enforced by the target services. ImportService is a translator and orchestrator, not a validator of baseball domain rules. Its job is to parse, stage, and faithfully deliver import rows to the correct gRPC endpoint in the correct order.

**Out of scope:** live game data, roster updates, any data that is not reference data. Those belong to future services.

---

## Architecture

**Clean Architecture + DDD + CQRS**, per repo conventions. Dependency rule and layer structure follow `PlayerService` exactly, with two intentional deviations documented below.

### Deviation 1 — HTTP Minimal API, not gRPC

File upload is the primary intake path. gRPC is unsuitable for multipart file streaming at this volume. The Presentation layer uses ASP.NET Core minimal API endpoints instead of a gRPC service. The in-house CQRS dispatcher, command/query handler pattern, `ErrorOr` returns, and FluentValidation validators are all identical to other services — only the transport differs.

### Deviation 2 — No Kafka / outbox

Domain events raised by `ImportJob` and `ImportRow` aggregates are **not** published to Kafka. Import lifecycle events (`ImportJobCreated`, `ImportRowSucceeded`, etc.) are internal administrative concerns — no downstream service subscribes to them. The outbox infrastructure is omitted entirely. The `IDomainEvent` / `OutboxEventTypeAttribute` types exist in the Domain layer (kept for consistency and future extensibility), but there is no `OutboxMessage` table, no `OutboxPoller`, and no `Baseball.Messaging` package reference.

**Stack:** .NET 10, PostgreSQL via EF Core 10 (Npgsql), `ErrorOr`, `FluentValidation`, Serilog. In-house CQRS dispatcher (no MediatR). gRPC client packages for League, Team, Stadium, Season, and Player services (from `Baseball.Contracts.*`) are referenced only in Infrastructure.

**Outbound gRPC endpoints** — ImportService calls sibling services on their HTTP/2 gRPC ports (configure under `ServiceEndpoints` in `appsettings.json`):

| Service | gRPC address |
|---|---|
| LeagueService | `http://localhost:5100` |
| PlayerService | `http://localhost:5200` |
| TeamService | `http://localhost:5300` |
| StadiumService | `http://localhost:5400` |
| SeasonService | `http://localhost:5500` |

ImportService itself has **no gRPC listener** — it is HTTP/1.1 only (Minimal API). No Kestrel endpoint configuration is required.

---

## Domain Model

### Why Two Aggregate Roots

A naive model would make `ImportRow` a child-entity collection on `ImportJob`. This is rejected for three reasons:

1. The polling worker queries rows **directly**, filtered by status and ordered by entity priority — this is a cross-aggregate query that requires `ImportRow` to be independently addressable.
2. Each row has its own independent lifecycle (status transitions happen row-by-row in the worker, not job-at-a-time).
3. Jobs for scheduled games contain thousands of rows; eager-loading the full collection on the aggregate would be prohibitive.

`ImportJob` and `ImportRow` are therefore **separate aggregate roots**. The job holds summary counters; the rows are accessed via `IImportRowRepository`.

---

### Aggregate: `ImportJob`

```
ImportJob (AggregateRoot<ImportJobId>)
├── FileName          (string)
├── EntityType        (EntityType enum)
├── Source            (ImportSource enum)
├── Status            (ImportJobStatus enum)
├── AllOrNothing      (bool)
├── TotalRows         (int)
├── SucceededRows     (int)
├── FailedRows        (int)
├── CreatedAt         (DateTimeOffset)
└── CompletedAt       (DateTimeOffset?)
```

**`EntityType` enum:** `League`, `Conference`, `Division`, `Team`, `Stadium`, `Season`, `TeamSeason`, `ScheduledGame`.

**`ImportSource` enum:** `Retrosheet`, `MlbStatsApi`. New sources are added to this enum before new parsers are implemented.

**`ImportJobStatus` enum:** `Pending`, `Validating`, `ValidationFailed`, `Processing`, `Completed`, `Failed`.

- `Validating` — only used when `AllOrNothing = true`; the worker is running the validation pass.
- `ValidationFailed` — terminal; at least one row failed validation and no imports were executed.
- `Failed` — terminal; all rows were processed but at least one import failed (rows may be retried).

**Factory:** `ImportJob.Create(fileName, entityType, source, totalRows, allOrNothing)` — validates fields, raises `ImportJobCreated`.

**Mutating methods:**

| Method | Notes |
|---|---|
| `MarkValidating()` | `Pending → Validating`. Only valid when `AllOrNothing = true`. |
| `MarkValidationFailed()` | `Validating → ValidationFailed`. Raises `ImportJobValidationFailed`. Terminal — no rows were imported. |
| `MarkProcessing()` | `Pending → Processing` (non-all-or-nothing) or `Validating → Processing` (after a clean validation pass). Idempotent if already `Processing`. |
| `RecordRowOutcome(succeeded: bool)` | Increments `SucceededRows` or `FailedRows`. When `SucceededRows + FailedRows == TotalRows` the job auto-transitions to `Completed` (zero failed) or `Failed` (at least one failed), sets `CompletedAt`, and raises `ImportJobCompleted` or `ImportJobFailed`. |

**Invariants:**
- `TotalRows > 0`.
- `SucceededRows + FailedRows <= TotalRows`.
- `MarkValidating()` may only be called when `AllOrNothing = true`.
- Status transitions are one-way: `Pending → [Validating →] Processing → Completed | Failed`, and `Validating → ValidationFailed`. `ValidationFailed` and `Completed` cannot be re-opened.

---

### Aggregate: `ImportRow`

```
ImportRow (AggregateRoot<ImportRowId>)
├── ImportJobId       (reference — not a navigation property in the domain)
├── EntityType        (EntityType enum — denormalized from job for query efficiency)
├── Source            (ImportSource enum — denormalized from job)
├── ExternalId        (string — stable key from source system used for idempotency)
├── RawPayload        (string — neutral row DTO serialized as JSON)
├── Status            (ImportRowStatus enum)
├── ErrorMessage      (string?)
└── ProcessedAt       (DateTimeOffset?)
```

**`ImportRowStatus` enum:** `Pending`, `Processing`, `Succeeded`, `Failed`.

`RawPayload` stores the **neutral parsed DTO** serialized to JSON (e.g., `LeagueRowDto` serialized). The source-specific parser produces the neutral DTO during the upload command; the importer deserializes it. The `Source` column is preserved for auditability but the importer does not read it.

**Factory:** `ImportRow.Stage(importJobId, entityType, source, externalId, payload)` — raises `ImportRowStaged`.

**Mutating methods:**

| Method | Notes |
|---|---|
| `MarkProcessing()` | `Pending → Processing`. If already `Processing` or `Succeeded`, no-op (supports re-entrant worker safety). |
| `MarkSucceeded(processedAt)` | `Processing → Succeeded`. Raises `ImportRowSucceeded`. |
| `MarkFailed(errorMessage, processedAt)` | `Processing → Failed`. Raises `ImportRowFailed`. |
| `ResetForRetry()` | `Failed → Pending`. Clears `ErrorMessage` and `ProcessedAt`. Raises `ImportRowRetried`. This is the only backwards status transition permitted. |

**Invariants:**
- `ExternalId` is non-empty.
- `RawPayload` is non-empty valid JSON.
- The `(ImportJobId, ExternalId)` pair is unique — the same external ID cannot appear twice in one job. Enforced by a unique index + Application-layer conflict check on staging.

---

### Domain Events

Events are raised on aggregates but **not** written to an outbox or published to Kafka. They exist for in-process handlers and future audit projections.

| Event | Aggregate | Discriminator |
|---|---|---|
| `ImportJobCreated` | ImportJob | `import.job-created` |
| `ImportJobCompleted` | ImportJob | `import.job-completed` |
| `ImportJobFailed` | ImportJob | `import.job-failed` |
| `ImportJobValidationFailed` | ImportJob | `import.job-validation-failed` |
| `ImportRowStaged` | ImportRow | `import.row-staged` |
| `ImportRowSucceeded` | ImportRow | `import.row-succeeded` |
| `ImportRowFailed` | ImportRow | `import.row-failed` |
| `ImportRowRetried` | ImportRow | `import.row-retried` |

---

## Parsing Abstraction

Parsing is the boundary between a source-specific CSV layout and the canonical neutral representation that the rest of the system operates on. Parsers are **source + entity type specific**. Importers are **entity type specific only**.

### CSV parsing library: CsvHelper

All parsers use **CsvHelper** (`CsvHelper` NuGet package). It is the only CSV dependency in this service. Reasons:

- **Header-based column mapping** — columns are matched by name, not position; source files with varying column order or extra columns parse correctly.
- **`ClassMap<TRowDto>`** — each parser declares a typed `ClassMap` that maps column names to DTO properties, applies `TypeConverter`s for enums and `DateOnly`, and marks optional columns with `.Optional()`. All mapping logic is co-located with the parser.
- **`DateOnly` support** — CsvHelper 31+ has native `DateOnly` converters; ISO-8601 date columns (`opened_on`, `effective_from`) parse without custom code.
- **Enum converters** — `EnumConverter` handles case-insensitive enum member name parsing (`OpenAir`, `NaturalGrass`, etc.) with a clear error on unrecognized values.
- **Per-row error context** — `CsvHelper` exposes the row number and bad field value when a parse fails, giving users actionable error messages.

**`CsvReader` setup (apply consistently across all parsers):**

```csharp
var config = new CsvConfiguration(CultureInfo.InvariantCulture)
{
    HasHeaderRecord = true,
    TrimOptions = TrimOptions.Trim,
    MissingFieldFound = null,          // allow optional columns to be absent
    HeaderValidated = null,            // validate headers manually in the ClassMap
    PrepareHeaderForMatch = args => args.Header.ToLowerInvariant().Replace("_", ""),
};
using var reader = new CsvReader(new StreamReader(csv), config);
```

`PrepareHeaderForMatch` normalises headers so `dim_lf`, `DimLf`, and `dimlf` all map to the same property. This is defensive — Retrosheet exports occasionally differ in capitalisation.

### `ICsvParser<TRowDto>` (Application abstraction)

```csharp
public interface ICsvParser<out TRowDto>
{
    EntityType EntityType { get; }
    ImportSource Source { get; }
    IEnumerable<TRowDto> Parse(Stream csv);
}
```

Implementations live in `Infrastructure/Parsing/<Source>/`. Each parser owns a `ClassMap<TRowDto>` inner class and uses the standard `CsvReader` setup above. CSV parsing errors (missing required column, type conversion failure, malformed data) surface as `CsvHelperException` caught by the `UploadImportFileCommandHandler` and converted to `ErrorOr` validation errors containing the row number and offending field.

### Neutral Row DTOs (Application layer)

Neutral DTOs live in `Application/RowDtos/`. They are the canonical in-memory shape for each entity type regardless of which source produced the data. Source-specific parsers are responsible for mapping their column layout to these types.

| Entity | DTO | Fields |
|---|---|---|
| League | `LeagueRowDto` | `ExternalId`, `Name`, `Abbreviation` |
| Conference | `ConferenceRowDto` | `ExternalId`, `Name`, `LeagueExternalId`, `EffectiveFrom` |
| Division | `DivisionRowDto` | `ExternalId`, `Name`, `ConferenceExternalId`, `EffectiveFrom` |
| Team | `TeamRowDto` | *(Phase 2)* |
| Stadium | `StadiumRowDto` | See [Stadium CSV Specification](#stadium-csv-specification) below |
| Season | `SeasonRowDto` | *(Phase 3)* |
| TeamSeason | `TeamSeasonRowDto` | *(Phase 3)* |
| ScheduledGame | `ScheduledGameRowDto` | *(Phase 3)* |

Adding a new source for an existing entity means implementing a new `ICsvParser<TRowDto>` that produces the same existing DTO. Adding a new entity means adding a DTO, at least one parser, and an importer.

### `ICsvParserFactory` (Application abstraction)

Resolves the correct `ICsvParser<object>` for a given `(EntityType, ImportSource)` pair. Returns a non-generic interface to allow runtime dispatch. Implementations live in Infrastructure and are populated by DI registration.

```csharp
public interface ICsvParserFactory
{
    bool TryGetParser(EntityType entityType, ImportSource source, out ICsvParser<object> parser);
}
```

Returns `false` (not throws) when no parser is registered — the command handler converts this to `Error.Validation`.

---

## Importing Abstraction

Importers are the boundary between the staged domain and the target reference-service gRPC APIs.

### `IEntityImporter` (Application abstraction)

```csharp
/// <summary>
/// Marker interface — allows the dispatcher to resolve importers without
/// knowing the DTO type at compile time. Never implement this directly;
/// implement IEntityImporter{TRowDto} instead.
/// </summary>
public interface IEntityImporter
{
    EntityType EntityType { get; }
    Task<ImportResult> ValidateAsync(object rowDto, CancellationToken ct);
    Task<ImportResult> ImportAsync(object rowDto, CancellationToken ct);
}

public interface IEntityImporter<in TRowDto> : IEntityImporter
{
    /// <summary>
    /// Read-only validation pass. Checks field constraints and cross-service
    /// existence of parent references (e.g., that a referenced LeagueExternalId
    /// exists). Does NOT issue any create commands. Used by the all-or-nothing
    /// validation phase before any writes occur.
    /// </summary>
    Task<ImportResult> ValidateAsync(TRowDto row, CancellationToken ct);

    Task<ImportResult> ImportAsync(TRowDto row, CancellationToken ct);
}

public record ImportResult(bool IsSuccess, string? ErrorMessage = null)
{
    public static ImportResult Success() => new(true);
    public static ImportResult Failure(string error) => new(false, error);
}
```

Each `IEntityImporter<TRowDto>` implementation is responsible for:
1. **Idempotency check** — call `GetBy<ExternalId>` on the target service. If the entity already exists, return `ImportResult.Success()` without re-creating.
2. **Creation command** — call the appropriate gRPC RPC (e.g., `RegisterLeague`, `AddConference`).
3. **gRPC status mapping** — `ALREADY_EXISTS` → success; `NOT_FOUND` for a referenced parent → `ImportResult.Failure`; transient errors (UNAVAILABLE, DEADLINE_EXCEEDED) → `ImportResult.Failure` (the row remains pending for retry); permanent gRPC errors → `ImportResult.Failure` with message.

Implementations live in `Infrastructure/Importing/<EntityType>/`.

### `IEntityImporterDispatcher` (Application abstraction)

The polling worker operates on raw `ImportRow` aggregates and cannot know the DTO type at compile time. The dispatcher bridges this gap:

```csharp
public interface IEntityImporterDispatcher
{
    Task<ImportResult> DispatchAsync(ImportRow row, CancellationToken ct);
}
```

The Infrastructure implementation reads `row.EntityType`, deserializes `row.RawPayload` to the matching DTO type via a registry, and delegates to the registered `IEntityImporter<TRowDto>`.

### `IImportRowProcessor` (Application abstraction)

Internal application-service interface used by the background worker. Encapsulates the row + job status update logic so the worker itself stays thin.

```csharp
public interface IImportRowProcessor
{
    Task ClaimAsync(ImportRowId rowId, CancellationToken ct);
    Task CompleteAsync(ImportRowId rowId, DateTimeOffset processedAt, CancellationToken ct);
    Task FailAsync(ImportRowId rowId, string errorMessage, DateTimeOffset processedAt, CancellationToken ct);
}
```

The implementation loads both `ImportRow` and its parent `ImportJob`, applies the transition methods, and saves via `IUnitOfWork`. Both aggregates are committed in the same transaction so job counters stay consistent with row statuses.

---

## Import Ordering (Entity Priority)

The polling worker selects `Pending` rows ordered by entity priority ascending, then `created_at` ascending. This guarantees that leagues exist before conferences, conferences before divisions, etc., even when jobs from different uploads are interleaved.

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

The priority values are defined as a static map in the Application layer (not in the Domain layer — they are a processing concern, not a domain concept).

**Strict ordering rule:** The worker must not begin processing rows at priority N until zero `Pending` or `Processing` rows exist at any priority < N. The worker enforces this per-batch: if lower-priority rows are still in flight, the current batch skips ahead only when those lower-priority rows are in `Succeeded` or `Failed` terminal states. Failed lower-priority rows block higher-priority processing until resolved (retried or deliberately skipped).

---

## Commands

### HTTP-facing (dispatched by Presentation)

| Command | Returns | Notes |
|---|---|---|
| `UploadImportFileCommand(fileName, entityType, source, csvStream, allOrNothing)` | `ImportJobId` | Creates `ImportJob`, parses CSV via `ICsvParserFactory`, stages all `ImportRow` aggregates. All in one transaction. Fails fast if the `(entityType, source)` combination has no registered parser. `allOrNothing` defaults to `false`. |
| `RetryFailedRowsCommand(importJobId)` | `Success` | Resets all `Failed` rows for the job back to `Pending` via `ImportRow.ResetForRetry()`. The parent job's `FailedRows` counter is decremented for each reset row. Invariant: only applicable to jobs in `Failed` status. Not applicable to `ValidationFailed` jobs (re-upload is expected instead). |

### Internal (called by `IImportRowProcessor`, not HTTP-facing)

The row lifecycle transitions (`ClaimAsync`, `CompleteAsync`, `FailAsync`) are exposed as the `IImportRowProcessor` application service rather than CQRS commands. This matches the pattern used by `OutboxPoller` in other services — internal background infrastructure calls application services directly rather than going through command dispatch.

---

## Queries

| Query | Notes |
|---|---|
| `GetImportJobQuery(importJobId)` | Returns job metadata and summary counts. |
| `GetImportJobRowsQuery(importJobId, status?, pageSize, page)` | Paginated rows for a job, optionally filtered by status. |
| `GetPendingRowsBatchQuery(batchSize)` | Used by the polling worker. Returns up to `batchSize` rows in priority order, skipping rows blocked by unresolved lower-priority failures. Returns `ImportRow` domain objects, not DTOs. |

---

## All-or-Nothing Mode

When `AllOrNothing = true` on an import job, the worker runs a **validate-then-execute** two-phase protocol before processing any row. This provides a best-effort safety net — if the CSV contains rows that would fail, the entire job is rejected before any writes happen.

### Why not true atomicity

Distributed transactions across service boundaries do not exist in this architecture. True rollback after partial execution is impossible without `DeleteStadium`-style compensating commands, which the reference services do not expose. All-or-nothing is therefore "as atomic as distributed systems allow": validate everything first, write nothing until all validations pass.

A race condition exists between the validation pass and the execution pass — another process could create a stadium between the two phases, causing an idempotency-skip rather than a failure. For a seeding tool this is acceptable and the expected outcome (idempotency-skip = already exists = success).

### Worker flow for all-or-nothing jobs

```
detect job.AllOrNothing = true AND job.Status = Pending:
  IImportJobProcessor.MarkValidating(jobId)
  GetAllPendingRowsForJob(jobId)           ← full collection, not batched
  for each row (may run concurrently):
    IEntityImporterDispatcher.ValidateAsync(row)
    collect result

  if any result failed:
    for each failed row:
      IImportRowProcessor.FailAsync(row.Id, "[Validation] " + error, now)
    IImportJobProcessor.MarkValidationFailed(jobId)
    → done. No imports. Job is terminal.

  if all results passed:
    IImportJobProcessor.MarkProcessing(jobId)
    → continue to normal execution phase (same as non-all-or-nothing)
```

Validation failures mark the row as `Failed` with the error message prefixed by `[Validation]` so the status endpoint clearly distinguishes validation failures from execution failures. Rows that passed validation remain `Pending` — only rows that failed are marked `Failed`.

### `ValidateAsync` contract

Each `IEntityImporter<TRowDto>.ValidateAsync` implementation performs only **read operations**:
- Required field presence checks that go beyond what FluentValidation already catches (e.g., validating that referenced parent external IDs exist in the target service via `GetByExternalId`).
- Conflict pre-detection: check if the external ID already maps to a different entity than expected (would cause a conflict on import).

`ValidateAsync` does **not** check whether the entity already exists and "should we skip it?" — that is idempotency logic owned by `ImportAsync`. A row that already exists passes validation cleanly; `ImportAsync` will skip it as an idempotency no-op.

---

## Background Worker: `ImportPollingWorker`

Structurally identical to `OutboxPollingPublisher` in other services. A `BackgroundService` that polls on a fixed interval.

```
loop:
  create DI scope
  detect any all-or-nothing jobs in Pending status → run validation phase (above)
  GetPendingRowsBatchQuery(batchSize)     ← only picks up rows from Processing-status jobs
  for each row:
    IImportRowProcessor.ClaimAsync(row.Id)
    IEntityImporterDispatcher.DispatchAsync(row)
    on ImportResult.IsSuccess → IImportRowProcessor.CompleteAsync(row.Id, now)
    on !ImportResult.IsSuccess → IImportRowProcessor.FailAsync(row.Id, error, now)
  delay PollingIntervalSeconds
```

`ImportPollingOptions` (configured via `appsettings.json → ImportPolling`):
- `PollingIntervalSeconds` (default: `5`)
- `BatchSize` (default: `50`)

The worker creates a new DI scope per poll cycle so scoped services (`ImportDbContext`) are disposed cleanly. Rows from the same batch may be processed concurrently if they have the same priority and are from independent entity types, but this is an implementation optimization — correctness requires strict ordering enforcement described above.

---

## Idempotency

Idempotency is enforced at the importer level, not at the row level. The importer checks for entity existence via `GetByExternalId` on the target service before issuing any create command. If the entity already exists, `ImportResult.Success()` is returned and the row is marked `Succeeded` without re-creating the entity.

This means:
- Re-uploading the same CSV file is safe — rows for already-existing entities skip cleanly.
- Retrying a failed job after a partial success is safe — already-completed rows that are re-attempted will detect the entity and no-op.

The `(import_job_id, external_id) UNIQUE` index prevents duplicate rows within a single job, but does not prevent the same external ID appearing in multiple jobs (which is intentional — corrective re-uploads are allowed).

---

## CSV Format Taxonomy

Different entities have different structural complexity. Three CSV patterns cover the full range:

### Pattern 1 — Flat Entity (simple entities)

One file, one row per entity. Compound value objects are flattened into prefixed columns. External IDs are represented as named columns — one column per known source (`retrosheet_id`, `mlb_stats_api_id`), nullable.

**When to use:** entities with a bounded, small number of external ID sources and no temporal period collections. Good for: Stadium, League (base registration).

**External ID column strategy:** Named columns per `ImportSource` enum value. If a source column is empty, no `AssignExternalId` command is issued for that source. If both `retrosheet_id` and `mlb_stats_api_id` are populated, the importer issues `RegisterEntity` then `AssignExternalId` for the second source after registration.

**The `external_id` column** is the primary idempotency key for `ImportRow.ExternalId`. Its value is the source system's own ID for this entity — e.g., the Retrosheet park code when uploading a Retrosheet file. The parser sets `ExternalId` from the column that matches the job's `ImportSource`. This is always one of the named source columns, not a synthetic value.

### Pattern 2 — Command-per-File (temporal/multi-command entities)

Each CSV file maps to one specific command type. Multiple files are uploaded sequentially (respecting the entity priority order) to fully initialize an entity with temporal history. The files are linked by `external_id`.

**When to use:** entities where full initialization requires multiple commands, especially when temporal periods must be established (e.g., `TeamIdentityPeriod`, `PlayerStatusPeriod`, conference/division activation periods). Also used for League (base registration file + conference file + division file).

**Example for Team:**
- `teams.csv` → `RegisterTeam` commands
- `team_identities.csv` → `AddTeamIdentityPeriod` commands (rows include `team_external_id`, `city`, `nickname`, `abbreviation`, `effective_from`)
- Each file is a separate upload with its own `ImportJob`

**Example for League (already documented):**
- `leagues.csv` → `RegisterLeague`
- `conferences.csv` → `AddConference`
- `divisions.csv` → `AddDivision`

### Pattern 3 — Inline Child Rows (small bounded collections)

When a parent entity has a small, bounded number of child records that are always seeded together, encode children as additional columns on the parent row rather than separate files.

**When to use:** when the child collection is always co-created with the parent and the count is small and bounded (e.g., a stadium's external IDs — at most one per source enum value). This is already covered by Pattern 1's named external ID columns.

**Do not use** for unbounded collections (aliases, temporal periods) — those belong in Pattern 2.

---

## Stadium CSV Specification

Stadium uses **Pattern 1** (flat entity). One row per stadium. Compound value objects (`Location`, `FieldDimensions`) are flattened with prefixes. External IDs use named source columns.

### `StadiumRowDto` fields

```csharp
public record StadiumRowDto(
    string ExternalId,           // = retrosheet_id when source=Retrosheet; mlb_stats_api_id when source=MlbStatsApi
    string Name,
    string City,
    string? State,               // null for international parks
    string Country,
    DateOnly OpenedOn,
    DateOnly? ClosedOn,          // null = still active
    StadiumType Type,
    StadiumOrientation Orientation,
    PlayingSurfaceType PlayingSurface,
    int Elevation,
    int? Capacity,
    int? DimLeftField,           // null = no dimensions recorded
    int? DimLeftCenter,          // null = not recorded (optional even when other dims present)
    int? DimCenter,
    int? DimRightCenter,         // null = not recorded (optional even when other dims present)
    int? DimRightField,
    string? RetrosheetId,        // null if not in Retrosheet
    string? MlbStatsApiId        // null if not in MLB Stats API
);
```

### CSV column spec

| Column | Required | Type | Notes |
|---|---|---|---|
| `external_id` | Yes | string | Primary idempotency key. Must match the job's source system ID. |
| `name` | Yes | string | Current marketing name. Max 200 chars. |
| `city` | Yes | string | |
| `state` | No | string | Empty for international venues. |
| `country` | Yes | string | ISO-like country name: `USA`, `Japan`, `South Korea`. |
| `opened_on` | Yes | ISO-8601 date | `YYYY-MM-DD` |
| `closed_on` | No | ISO-8601 date | Empty = still active. |
| `type` | Yes | enum name | `OpenAir`, `FixedRoof`, `RetractableRoof` |
| `orientation` | Yes | enum name | `N`, `NE`, `E`, `SE`, `S`, `SW`, `W`, `NW` |
| `playing_surface` | Yes | enum name | `NaturalGrass`, `ArtificialTurf`, `Hybrid` |
| `elevation` | Yes | int | Feet above sea level. Range: `[-1400, 15000]`. |
| `capacity` | No | int | Positive integer. Empty = unknown. |
| `dim_lf` | No* | int | Feet to left-field foul pole. *If any `dim_*` is present, `dim_lf`, `dim_cf`, and `dim_rf` must all be present. |
| `dim_lc` | No | int | Feet to left-center power alley. Optional even when other dims present. |
| `dim_cf` | No* | int | Feet to deepest center. Required when any dim column is present. |
| `dim_rc` | No | int | Feet to right-center power alley. Optional. |
| `dim_rf` | No* | int | Feet to right-field foul pole. Required when any dim column is present. |
| `retrosheet_id` | No | string | Retrosheet park code (e.g. `BOS07`). |
| `mlb_stats_api_id` | No | string | MLB Stats API venue ID (e.g. `4`). |

### Dimension consistency rule

The three "required when present" dimension columns (`dim_lf`, `dim_cf`, `dim_rf`) form a group. The parser enforces: either all three are empty (no dimensions recorded) or all three are non-empty (complete minimum dimensions). Providing some but not all three is a parse error.

`dim_lc` and `dim_rc` are independently optional — they may be present or absent regardless of the other dimension columns.

### Enum value format

All enum columns use the **C# enum member name** (case-insensitive, trimmed on parse). Accepted values are validated by the parser against the live enum; an unrecognized value is a parse error, not a row failure.

### Example rows

```csv
external_id,name,city,state,country,opened_on,closed_on,type,orientation,playing_surface,elevation,capacity,dim_lf,dim_lc,dim_cf,dim_rc,dim_rf,retrosheet_id,mlb_stats_api_id
BOS07,Fenway Park,Boston,MA,USA,1912-04-20,,OpenAir,SE,NaturalGrass,20,37755,310,,390,,302,BOS07,4
COL01,Coors Field,Denver,CO,USA,1995-04-26,,OpenAir,NE,NaturalGrass,5280,50144,347,390,415,375,350,COL01,29
PHI13,Citizens Bank Park,Philadelphia,PA,USA,2004-04-12,,OpenAir,NE,NaturalGrass,20,43647,330,369,401,369,330,PHI13,2681
TOR02,Rogers Centre,Toronto,,Canada,1989-06-05,,RetractableRoof,N,ArtificialTurf,287,49282,328,375,400,375,328,TOR02,14
HOU03,Astrodome,Houston,TX,USA,1965-04-09,2000-01-01,FixedRoof,N,ArtificialTurf,40,54816,330,,400,,330,HOU03,
```

Notes on these examples:
- `TOR02` (Rogers Centre) has no `state` — Canada uses a blank state column.
- `HOU03` (Astrodome) has `closed_on` set and no `mlb_stats_api_id` (not in the current API).
- `BOS07` and `TOR02` have no `dim_lc`/`dim_rc` — only the three required dimension columns.
- `COL01` and `PHI13` provide all five dimension columns.

### Importer behavior

`StadiumImporter.ImportAsync(StadiumRowDto, ct)`:
1. Call `GetStadiumByExternalId(source, row.ExternalId)` — if found, **idempotency skip** (return success).
2. Issue `RegisterStadium` with all fields. Construct `FieldDimensions` only if `DimLeftField`, `DimCenter`, and `DimRightField` are all non-null.
3. For each additional external ID column that is non-empty AND differs from the primary `ExternalId` source: issue `AssignStadiumExternalId(stadiumId, source, value)`.
4. Return success.

`StadiumImporter.ValidateAsync(StadiumRowDto, ct)`:
1. Check required fields are non-empty (redundant with parser but explicit).
2. Check dimension consistency: not (some dim columns present but not all three required).
3. No cross-service calls needed for Stadium — it has no parent references.
4. Return success or failure with message.

---

## Future: API-Driven Imports

**Not implemented in Phase 1. Documented here for design continuity.**

The `UploadImportFileCommand` handler receives a `Stream` from the HTTP layer. The seam for API-driven imports is a `IImportSource` abstraction that would replace the stream-based intake:

```csharp
/// <summary>
/// Produces staged neutral RowDtos from a data source.
/// Phase 1: CsvImportSource wraps an uploaded Stream.
/// Phase 2: API source implementations (MlbStatsApiLeagueSource, etc.) call
///          external HTTP APIs and produce the same neutral RowDtos — no parser required.
/// </summary>
public interface IImportSource
{
    string SourceName { get; }
    EntityType EntityType { get; }
    Task<IReadOnlyList<StagedRowData>> ProduceRowsAsync(CancellationToken ct);
}

public record StagedRowData(string ExternalId, object RowDto);
```

When API sources are added:
- Implement `IImportSource` per `(source, entityType)` pair.
- Add `TriggerApiImportCommand(entityType, source)` → calls `ProduceRowsAsync`, stages rows, creates an `ImportJob` with `fileName = $"api:{source}:{entityType}:{timestamp}"`.
- The polling worker and importers are unchanged — they see the same staged `ImportRow` records regardless of origin.
- API pull scheduling belongs in the Import Service's own scheduler (a `CronTrigger` or a `ScheduledBackgroundService`), not in `Baseball.SharedKernel`.

---

## Presentation Layer

HTTP Minimal API. No gRPC.

### Endpoints

| Method | Path | Description |
|---|---|---|
| `POST` | `/import/jobs` | Upload CSV. Multipart form: `file`, `entityType`, `source`, `allOrNothing` (bool, default `false`). Returns `{ importJobId }`. |
| `GET` | `/import/jobs/{id}` | Job status and summary counts. |
| `GET` | `/import/jobs/{id}/rows` | Paginated rows. Query: `status?`, `page`, `pageSize`. |
| `POST` | `/import/jobs/{id}/retry` | Reset all `Failed` rows to `Pending`. |

### Auth

All `POST` endpoints require authentication. `GET` endpoints are open (informational). Matches the auth posture of write commands across other services.

### FluentValidation

Each command has a FluentValidation `IValidator<TCommand>` registered in `Presentation/Validators/`. The command dispatcher pipeline runs validation before the handler, converting failures to `ErrorOr` validation errors. gRPC is absent but the dispatcher pipeline is identical to other services.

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
│   ├── Enums/
│   │   ├── EntityType.cs
│   │   ├── ImportSource.cs
│   │   ├── ImportJobStatus.cs
│   │   └── ImportRowStatus.cs
│   ├── ValueObjects/
│   │   ├── ImportJobId.cs
│   │   └── ImportRowId.cs
│   ├── Events/
│   │   ├── ImportJobCreated.cs
│   │   ├── ImportJobCompleted.cs
│   │   ├── ImportJobFailed.cs
│   │   ├── ImportRowStaged.cs
│   │   ├── ImportRowSucceeded.cs
│   │   ├── ImportRowFailed.cs
│   │   └── ImportRowRetried.cs
│   ├── AggregateRoot.cs
│   ├── Entity.cs
│   ├── ValueObject.cs
│   ├── IDomainEvent.cs
│   ├── OutboxEventTypeAttribute.cs        -- kept for consistency; no outbox table
│   └── DomainException.cs
├── Application/
│   ├── Abstractions/
│   │   ├── Messaging/
│   │   │   ├── ICommand.cs
│   │   │   ├── ICommandHandler.cs
│   │   │   ├── IQuery.cs
│   │   │   └── IQueryHandler.cs
│   │   ├── Repositories/
│   │   │   ├── IImportJobRepository.cs
│   │   │   ├── IImportRowRepository.cs
│   │   │   └── IUnitOfWork.cs
│   │   ├── Contexts/
│   │   │   ├── IImportDbContext.cs
│   │   │   └── IImportDbQueryContext.cs
│   │   ├── Parsing/
│   │   │   ├── ICsvParser.cs
│   │   │   └── ICsvParserFactory.cs
│   │   └── Importing/
│   │       ├── IEntityImporter.cs
│   │       ├── IEntityImporterDispatcher.cs
│   │       ├── IImportRowProcessor.cs
│   │       └── ImportResult.cs
│   ├── Commands/
│   │   ├── UploadImportFile/
│   │   │   ├── UploadImportFileCommand.cs
│   │   │   ├── UploadImportFileCommandHandler.cs
│   │   │   └── UploadImportFileValidator.cs
│   │   └── RetryFailedRows/
│   │       ├── RetryFailedRowsCommand.cs
│   │       ├── RetryFailedRowsCommandHandler.cs
│   │       └── RetryFailedRowsValidator.cs
│   ├── Queries/
│   │   ├── GetImportJob/
│   │   │   ├── GetImportJobQuery.cs
│   │   │   └── GetImportJobQueryHandler.cs
│   │   └── GetImportJobRows/
│   │       ├── GetImportJobRowsQuery.cs
│   │       └── GetImportJobRowsQueryHandler.cs
│   ├── RowDtos/
│   │   ├── LeagueRowDto.cs
│   │   ├── ConferenceRowDto.cs
│   │   ├── DivisionRowDto.cs
│   │   └── (future: TeamRowDto, StadiumRowDto, SeasonRowDto, ...)
│   ├── ImportPriority.cs                  -- static entity-type priority map
│   └── DependencyInjection.cs
├── Infrastructure/
│   ├── Persistence/
│   │   ├── ImportDbContext.cs             -- implements IImportDbContext + IImportDbQueryContext
│   │   ├── ImportDbContextDesignTimeFactory.cs
│   │   ├── PersistenceModels/
│   │   │   ├── ImportJobPersistenceModel.cs
│   │   │   └── ImportRowPersistenceModel.cs
│   │   ├── Configurations/
│   │   │   ├── ImportJobConfiguration.cs
│   │   │   └── ImportRowConfiguration.cs
│   │   ├── Mappers/
│   │   │   ├── ImportJobMapper.cs
│   │   │   ├── ImportJobRehydrator.cs
│   │   │   ├── ImportRowMapper.cs
│   │   │   └── ImportRowRehydrator.cs
│   │   └── Migrations/
│   ├── Repositories/
│   │   ├── ImportJobRepository.cs
│   │   ├── ImportRowRepository.cs
│   │   ├── SynchronizedRepository.cs     -- same generic base as other services
│   │   └── UnitOfWork.cs
│   ├── Parsing/
│   │   ├── Retrosheet/
│   │   │   ├── RetrosheetLeagueParser.cs
│   │   │   ├── RetrosheetConferenceParser.cs
│   │   │   └── RetrosheetDivisionParser.cs
│   │   ├── MlbStatsApi/                  -- stub directory, no files yet
│   │   └── CsvParserFactory.cs
│   ├── Importing/
│   │   ├── League/
│   │   │   ├── LeagueImporter.cs         -- calls LeagueService RegisterLeague + GetLeagueByExternalId
│   │   │   ├── ConferenceImporter.cs     -- calls LeagueService AddConference
│   │   │   └── DivisionImporter.cs       -- calls LeagueService AddDivision
│   │   ├── EntityImporterDispatcher.cs   -- resolves by EntityType, deserializes RawPayload, delegates
│   │   └── ImportRowProcessor.cs         -- implements IImportRowProcessor
│   ├── BackgroundServices/
│   │   ├── ImportPollingWorker.cs
│   │   └── ImportPollingOptions.cs
│   └── DependencyInjection.cs
└── Presentation/
    ├── Endpoints/
    │   ├── ImportJobEndpoints.cs
    │   └── ImportRowEndpoints.cs
    ├── Validators/
    │   ├── UploadImportFileRequestValidator.cs
    │   └── RetryFailedRowsRequestValidator.cs
    ├── DependencyInjection.cs
    └── Program.cs
```

---

## Persistence Notes

Two tables. No outbox table.

```sql
import_jobs (
    id              uuid        PRIMARY KEY,
    file_name       text        NOT NULL,
    entity_type     text        NOT NULL,
    source          text        NOT NULL,
    status          text        NOT NULL,   -- Pending|Validating|ValidationFailed|Processing|Completed|Failed
    all_or_nothing  boolean     NOT NULL DEFAULT false,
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
    status          text        NOT NULL,
    priority        int         NOT NULL,   -- denormalized from ImportPriority.For(EntityType); used for polling order
    error_message   text,
    processed_at    timestamptz
)
```

**Indexes on `import_rows`:**
- `(status, priority)` — primary index for the polling worker's priority-ordered query. `priority` is a denormalized integer (see `ImportPriority`) — indexing it directly is more efficient than joining or computing from `entity_type`.
- `(import_job_id)` — for `GetImportJobRows`.
- `(import_job_id, external_id) UNIQUE` — prevents duplicate external IDs within a job.

**`ImportDbContext`** implements both `IImportDbContext` (write surface used by repositories and `ImportRowProcessor`) and `IImportDbQueryContext` (read surface exposing `DbSet<>` as `AsNoTracking()` `IQueryable`). Query handlers depend on `IImportDbQueryContext` so they cannot pollute the change tracker. This is identical to the split-DbContext pattern used in PlayerService and other services.

**Persistence models are separate from domain entities.** `ImportJobPersistenceModel` and `ImportRowPersistenceModel` are flat EF DTOs. `ImportJobMapper` / `ImportJobRehydrator` and `ImportRowMapper` / `ImportRowRehydrator` convert between domain and persistence layers. Follows the same `IMapper<,>` / `IRehydrator<,>` interfaces as other services.

---

## Invariants Summary

| Aggregate | Invariant |
|---|---|
| `ImportJob` | `TotalRows > 0` |
| `ImportJob` | `SucceededRows + FailedRows <= TotalRows` |
| `ImportJob` | Status transitions: `Pending → [Validating → ValidationFailed \| Processing] → Completed\|Failed` |
| `ImportJob` | `MarkValidating()` only valid when `AllOrNothing = true` |
| `ImportJob` | `CompletedAt` is set only when status reaches `Completed`, `Failed`, or `ValidationFailed` |
| `ImportRow` | `ExternalId` is non-empty |
| `ImportRow` | `RawPayload` is non-empty valid JSON |
| `ImportRow` | `(ImportJobId, ExternalId)` is unique within a job |
| `ImportRow` | Status is one-way except `Failed → Pending` (explicit retry) |
| `ImportRow` | `ProcessedAt` is set only when status reaches `Succeeded` or `Failed` |
| Processing order | Rows at priority N are not dispatched while rows at priority < N are `Pending` or `Processing` |

Invariant violations throw `DomainException`. Expected failures (not found, conflict, validation) use `ErrorOr` and never throw.

---

## Retrosheet CSV Shapes (Phase 1)

Reference for the parser implementations. Column names are matched by header, case-insensitive.

### leagues.csv → `LeagueRowDto`

| Column | Field | Notes |
|---|---|---|
| `external_id` | `ExternalId` | e.g. `NL`, `AL`, `FL` |
| `name` | `Name` | e.g. `National League` |
| `abbreviation` | `Abbreviation` | e.g. `NL` |

### conferences.csv → `ConferenceRowDto`

| Column | Field | Notes |
|---|---|---|
| `external_id` | `ExternalId` | e.g. `NL-AM` |
| `name` | `Name` | e.g. `American Division` |
| `league_external_id` | `LeagueExternalId` | Foreign ref to a `LeagueRowDto.ExternalId` |
| `effective_from` | `EffectiveFrom` | ISO-8601 date, e.g. `1876-04-22` |

### divisions.csv → `DivisionRowDto`

| Column | Field | Notes |
|---|---|---|
| `external_id` | `ExternalId` | e.g. `AL-WEST` |
| `name` | `Name` | e.g. `American League West` |
| `conference_external_id` | `ConferenceExternalId` | Foreign ref to a `ConferenceRowDto.ExternalId` |
| `effective_from` | `EffectiveFrom` | ISO-8601 date |

---

## Open Questions

| Question | Status |
|---|---|
| Pagination strategy for `GetImportJobRows` — cursor vs. offset? | Deferred — start with offset, switch if jobs exceed ~10k rows |
| Concurrency model for the polling worker — single-threaded batch or `Parallel.ForEachAsync`? | Start single-threaded; parallelize within a priority level once baseline is established |
| Auth mechanism — JWT bearer or API key? | Deferred — match whatever the other services adopt |
| MlbStatsApi CSV column shapes | Deferred — document when first MLB Stats API source is added |
| Retry backoff — should repeated failures back off, or always retry on next poll? | Start with immediate retry; add exponential backoff if noisy failures emerge |
| Should `ValidationFailed` jobs be retryable (re-upload vs. repair-and-retry)? | Current design: re-upload a corrected CSV (new job). `ResetForRetry` is not applicable to `ValidationFailed`. |
| Stadium dimension constraint: enforce `dim_lc < dim_cf` and `dim_rf < dim_lc`? | Deferred — start without physical-plausibility bounds; flag outliers at the prediction layer. |
| Should `ValidateAsync` also check that the stadium's external ID isn't already claimed by a different entity than expected? | Yes — if `GetStadiumByExternalId` returns a result AND it's a different stadium than the one being imported, that's a conflict and should fail validation. Document in `StadiumImporter` implementation notes. |

---

## Implementation Status

**Domain and Application layers pending.** The project stub exists at `ImportService/` with a bare `Program.cs`. Phase 1 build target is league import (league + conference + division parsers and importers) across all four layers plus EF migrations.

### Build phases (use `/construct-service` per phase)

| Phase | Scope |
|---|---|
| 1 | Core infrastructure + League import: all four layers, `ImportJob`/`ImportRow` aggregates, `AllOrNothing` validation phase, Retrosheet league/conference/division parsers + importers, EF initial migration |
| 2 | Stadium import: `StadiumRowDto` (fully specified above), Retrosheet stadium parser + `StadiumImporter` (Pattern 1 flat entity) |
| 3 | Team import: Pattern 2 multi-file (base registration + identity period files) |
| 4 | Season + TeamSeason + ScheduledGame import |
| 5 | API-driven import sources (`IImportSource`, `TriggerApiImportCommand`) |
