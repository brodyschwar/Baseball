# LeagueService

Owns `League`, `Conference`, and `Division`. The canonical authority for what leagues, conferences, and divisions exist — and what structure was in effect on any given date. Primary consumer is the Season Service, which uses this service to validate alignment at schedule time.

See the **root `CLAUDE.md`** for architecture conventions (Clean Architecture, CQRS, outbox, temporal period pattern, etc.). This document covers only what is LeagueService-specific.

---

## Architecture

**Tech stack:** .NET 10, gRPC (`Grpc.AspNetCore`) + JSON transcoding (`Microsoft.AspNetCore.Grpc.JsonTranscoding`), PostgreSQL via EF Core 10 (Npgsql), `ErrorOr`, `FluentValidation`, Serilog. In-house CQRS dispatcher (no MediatR). Outbox → Kafka via `OutboxPollingPublisher`.

**No auth, no multi-tenancy.** Single `ExceptionMappingInterceptor` in the gRPC pipeline.

**Ports:**

| Endpoint | URL | Protocol |
|---|---|---|
| gRPC | `http://localhost:5100` | HTTP/2 |
| REST / JSON transcoding | `http://localhost:5101` | HTTP/1.1 |

Cross-service callers (e.g., SeasonService) connect to the gRPC port (5100). REST/curl testing uses the transcoding port (5101). See root CLAUDE.md → *Kestrel endpoint configuration* for the rationale.

**Database:** `baseball_leagues`

---

## Domain Model

### Aggregate: `League : AggregateRoot<LeagueId>`

```
League
├── Name           (string, required, max 128)
├── Abbreviation   (string, required, max 16, e.g. "MLB", "NPB", "KBO")
├── ExternalIds    (collection of LeagueExternalId value objects)
└── Conferences    (collection of Conference child entities)
    └── Conference
        ├── Name        (string, required, max 128)
        ├── EffectiveFrom   (DateOnly)
        ├── EffectiveTo     (DateOnly?, null = still active)
        └── Divisions   (collection of Division child entities)
            └── Division
                ├── Name          (string, required, max 128)
                ├── EffectiveFrom (DateOnly)
                └── EffectiveTo   (DateOnly?, null = still active)
```

The aggregate nests the full hierarchy (League → Conference → Division). This is intentional: structural queries always need the whole hierarchy, and there is no meaningful edit concurrency between conferences within a league. If this ever grows to thousands of leaf divisions (MiLB scale), revisit as a separate aggregate, but for now keep it co-located.

### Design decision: Conference/Division temporal model

Conferences and divisions each have a single lifespan `[EffectiveFrom, EffectiveTo)`. This differs from `PlayerStatusPeriod` (where one player has many sequential periods). Here there is **one entity per conference/division activation**: if the AL West were deactivated and reactivated decades later as a genuinely new structure, that would be a new `ConferenceId`. The pattern is:

- `EffectiveTo == null` → conference/division is currently active.
- `EffectiveTo != null` → it has been deactivated and that date is the exclusive end of its lifespan.
- `AddConference` / `AddDivision` always create a new entity with an open end.
- `DeactivateConference` / `DeactivateDivision` set `EffectiveTo`, closing the lifespan.
- **Future-dated deactivations are allowed** (e.g. "AL West closes at end of season 2026-11-01") because league restructuring is often announced in advance.
- Renames (`RenameConference`, `RenameDivision`) mutate the name in place — they do not create a new entity. The event log (outbox) provides the rename audit trail.

**Query contract:** consumers always use `GetLeagueStructureOn(leagueId, date)` rather than assuming all conferences/divisions with `EffectiveTo == null` are currently active. The `EffectiveTo == null` entities are the *terminal* state; future-dated deactivations may already be set.

### Child Entity: `Conference : Entity<ConferenceId>`

| Property | Type | Notes |
|---|---|---|
| `ConferenceId` | `ConferenceId` (value object) | New GUID on creation |
| `Name` | `string` | Max 128 chars |
| `EffectiveFrom` | `DateOnly` | Start of activation |
| `EffectiveTo` | `DateOnly?` | null = open; set by `DeactivateConference` |
| `Divisions` | `IReadOnlyList<Division>` | Child collection |

Derived: `IsActive => EffectiveTo == null`, `WasActiveOn(date) => EffectiveFrom <= date && (EffectiveTo == null || EffectiveTo > date)`.

### Child Entity: `Division : Entity<DivisionId>`

| Property | Type | Notes |
|---|---|---|
| `DivisionId` | `DivisionId` (value object) | New GUID on creation |
| `ConferenceId` | `ConferenceId` | Stored for flat lookups |
| `Name` | `string` | Max 128 chars |
| `EffectiveFrom` | `DateOnly` | Start of activation |
| `EffectiveTo` | `DateOnly?` | null = open |

Derived: `IsActive => EffectiveTo == null`, `WasActiveOn(date)` same logic.

**`ConferenceId` is stored on `Division`** to make `GetDivisionById` fast (no join to conference table needed) and to allow Season Service to verify which conference a division belongs to in a single gRPC call.

### Value Objects

**`LeagueId`** — `record struct LeagueId(Guid Value)` with `.New()` and `.From(Guid)` factory methods. Same pattern as `PlayerId`, `TeamId`.

**`ConferenceId`** — same pattern.

**`DivisionId`** — same pattern.

**`LeagueExternalId`** — value object (not an entity; no separate ID):

```csharp
public record LeagueExternalId(LeagueExternalIdSource Source, string Value);

public enum LeagueExternalIdSource { MlbStatsApi = 1, Retrosheet = 2 }
```

Uniqueness: `(Source, Value)` globally unique across all leagues (enforced by unique index + conflict check in UnitOfWork).

### Key Invariants

**On `RegisterLeague`:**
- Name and Abbreviation must be non-empty.
- Abbreviation must be unique across all leagues (enforced by unique DB index; conflict surfaced via `IUnitOfWork.UniqueViolationCode`).

**On `AddConference`:**
- Name must be non-empty.
- `effectiveFrom` must be a valid date.
- No active conference with the same name already exists in this league (warn: this is a business rule, not a uniqueness DB constraint — enforce in the aggregate by checking `_conferences`).

**On `AddDivision`:**
- The target `conferenceId` must belong to this league aggregate's conference collection.
- The conference must be active (no `EffectiveTo` set before `effectiveFrom` of new division).
- No active division with the same name already exists in that conference.

**On `DeactivateConference`:**
- The conference must currently be active (`EffectiveTo == null`).
- `effectiveTo` must be `> EffectiveFrom` of the conference.
- **All active child divisions are automatically deactivated with the same `effectiveTo`.** The command does not require callers to deactivate divisions first — the aggregate closes them atomically. Each auto-deactivated division raises its own `DivisionDeactivated` event.

**On `DeactivateDivision`:**
- The division must be active.
- `effectiveTo` must be `> EffectiveFrom` of the division.

**On `AssignLeagueExternalId`:**
- `(Source, Value)` must not already exist on any other league (DB-level unique index; same conflict handling as TeamService).
- Assigning the same `(Source, Value)` that is already on *this* league is idempotent (no error, no event).

**On `RemoveLeagueExternalId`:**
- If the `(Source)` is not present, return `Error.NotFound`.

---

## Application Layer

### Commands

All command handlers follow the pattern: resolve aggregate → mutate → `unitOfWork.CommitAsync()`. Each lives in `Application/Commands/League/<CommandName>/`.

| Command | Request Fields | Return | Handler Notes |
|---|---|---|---|
| `RegisterLeague` | `Name`, `Abbreviation` | `LeagueId` | Creates league with no conferences yet. Raises `LeagueRegistered`. |
| `AddConference` | `LeagueId`, `Name`, `EffectiveFrom` | `ConferenceId` | Loads league aggregate, calls `league.AddConference(...)`. Raises `ConferenceAdded`. |
| `AddDivision` | `LeagueId`, `ConferenceId`, `Name`, `EffectiveFrom` | `DivisionId` | Loads league aggregate, calls `league.AddDivision(conferenceId, ...)`. Validates conference belongs to this league inside aggregate. Raises `DivisionAdded`. |
| `RenameLeague` | `LeagueId`, `NewName` | `Success` | Simple name mutation. Raises `LeagueRenamed`. |
| `RenameConference` | `LeagueId`, `ConferenceId`, `NewName` | `Success` | Raises `ConferenceRenamed`. |
| `RenameDivision` | `LeagueId`, `DivisionId`, `NewName` | `Success` | Raises `DivisionRenamed`. |
| `DeactivateConference` | `LeagueId`, `ConferenceId`, `EffectiveTo` | `Success` | Deactivates conference + all active child divisions. May raise multiple `DivisionDeactivated` events before one `ConferenceDeactivated`. |
| `DeactivateDivision` | `LeagueId`, `DivisionId`, `EffectiveTo` | `Success` | Raises `DivisionDeactivated`. |
| `AssignLeagueExternalId` | `LeagueId`, `Source`, `Value` | `Success` | Idempotent on same-league same-source re-assign. Raises `LeagueExternalIdAssigned`. |
| `RemoveLeagueExternalId` | `LeagueId`, `Source` | `Success` | Raises `LeagueExternalIdRemoved`. |

**Note on `RenameConference` / `RenameDivision`:** The handler loads the full league aggregate (league is the aggregate root — you cannot load a conference in isolation). The mutation method navigates to the correct child and renames it.

### Queries

Query handlers live in `Presentation/GRPC/League/<QueryName>/` (matching the PlayerService pattern where query handlers that only serve gRPC live in the Presentation layer).

The exception is `FindLeagueByExternalIdQueryHandler`, which may be reused internally, so it lives in `Application/Queries/League/`.

| Query | Parameters | Return | Notes |
|---|---|---|---|
| `GetLeagueById` | `LeagueId` | `League` (full snapshot) | All conferences + divisions, all effective ranges. |
| `GetLeagueByExternalId` | `Source`, `Value` | `League` | Identity resolution. Joins `league_external_ids` → `leagues`, then loads full structure. |
| `GetLeagueStructureOn` | `LeagueId`, `DateOnly` | `LeagueStructureSnapshot` | **Primary read path for Season Service.** Returns only conferences/divisions whose range contains the requested date. See Performance section. |
| `GetAllLeagues` | `IncludeInactive?` | `IEnumerable<LeagueSummary>` | Summary projection: `(LeagueId, Name, Abbreviation, ExternalIds)`. No nested structure. |
| `GetDivisionById` | `DivisionId` | `DivisionDetail` | Returns `(DivisionId, ConferenceId, LeagueId, Name, EffectiveFrom, EffectiveTo)`. Used by Season Service to validate division membership without loading the full league. |

**`LeagueStructureSnapshot`** return type:
```
LeagueStructureSnapshot
├── LeagueId, Name, Abbreviation
└── Conferences[] (active on date)
    ├── ConferenceId, Name, EffectiveFrom, EffectiveTo
    └── Divisions[] (active on date, within this conference)
        └── DivisionId, ConferenceId, Name, EffectiveFrom, EffectiveTo
```

---

## Domain Events

Topic: **`ref.baseball.leagues`**. Partition key: `LeagueId`.

| Domain Event | Discriminator | Payload Highlights |
|---|---|---|
| `LeagueRegistered` | `league.registered` | `LeagueId`, `Name`, `Abbreviation`, `OccurredAt` |
| `ConferenceAdded` | `league.conference-added` | `LeagueId`, `ConferenceId`, `Name`, `EffectiveFrom`, `OccurredAt` |
| `DivisionAdded` | `league.division-added` | `LeagueId`, `ConferenceId`, `DivisionId`, `Name`, `EffectiveFrom`, `OccurredAt` |
| `LeagueRenamed` | `league.renamed` | `LeagueId`, `OldName`, `NewName`, `OccurredAt` |
| `ConferenceRenamed` | `league.conference-renamed` | `LeagueId`, `ConferenceId`, `OldName`, `NewName`, `OccurredAt` |
| `DivisionRenamed` | `league.division-renamed` | `LeagueId`, `ConferenceId`, `DivisionId`, `OldName`, `NewName`, `OccurredAt` |
| `ConferenceDeactivated` | `league.conference-deactivated` | `LeagueId`, `ConferenceId`, `EffectiveTo`, `OccurredAt` |
| `DivisionDeactivated` | `league.division-deactivated` | `LeagueId`, `ConferenceId`, `DivisionId`, `EffectiveTo`, `OccurredAt` |
| `LeagueExternalIdAssigned` | `league.external-id-assigned` | `LeagueId`, `Source`, `Value`, `OccurredAt` |
| `LeagueExternalIdRemoved` | `league.external-id-removed` | `LeagueId`, `Source`, `OccurredAt` |

**`ConferenceDeactivated` always follows its `DivisionDeactivated` siblings** — when `DeactivateConference` auto-closes child divisions, those events are raised first (in division order), then the `ConferenceDeactivated` event last. Downstream projections that care about structural integrity should process `DivisionDeactivated` before `ConferenceDeactivated`.

The `[OutboxEventType("...")]` discriminators on domain event records in this service **must** match the `LeagueEventTypes.*` string constants in `Baseball.Contracts.League.Events`. Never change a discriminator string after it has been published.

---

## Contract Surfaces

### gRPC Proto (`protos/league/v1/league_service.proto`)

```protobuf
syntax = "proto3";
package baseball.league.v1;
option csharp_namespace = "Baseball.Contracts.League.V1";

import "google/protobuf/wrappers.proto";
import "common/v1/date.proto";   // DateMessage shared with other services

// ── Command Service ──────────────────────────────────────────────────────────

service LeagueCommandService {
  rpc RegisterLeague         (RegisterLeagueRequest)         returns (RegisterLeagueResponse);
  rpc AddConference          (AddConferenceRequest)          returns (AddConferenceResponse);
  rpc AddDivision            (AddDivisionRequest)            returns (AddDivisionResponse);
  rpc RenameLeague           (RenameLeagueRequest)           returns (RenameLeagueResponse);
  rpc RenameConference       (RenameConferenceRequest)       returns (RenameConferenceResponse);
  rpc RenameDivision         (RenameDivisionRequest)         returns (RenameDivisionResponse);
  rpc DeactivateConference   (DeactivateConferenceRequest)   returns (DeactivateConferenceResponse);
  rpc DeactivateDivision     (DeactivateDivisionRequest)     returns (DeactivateDivisionResponse);
  rpc AssignLeagueExternalId (AssignLeagueExternalIdRequest) returns (AssignLeagueExternalIdResponse);
  rpc RemoveLeagueExternalId (RemoveLeagueExternalIdRequest) returns (RemoveLeagueExternalIdResponse);
}

// ── Query Service ─────────────────────────────────────────────────────────────

service LeagueQueryService {
  rpc GetLeagueById          (GetLeagueByIdRequest)          returns (GetLeagueByIdResponse);
  rpc GetLeagueByExternalId  (GetLeagueByExternalIdRequest)  returns (GetLeagueByExternalIdResponse);
  rpc GetLeagueStructureOn   (GetLeagueStructureOnRequest)   returns (GetLeagueStructureOnResponse);
  rpc GetAllLeagues          (GetAllLeaguesRequest)          returns (GetAllLeaguesResponse);
  rpc GetDivisionById        (GetDivisionByIdRequest)        returns (GetDivisionByIdResponse);
}

// ── Shared Message Types ─────────────────────────────────────────────────────

enum LeagueExternalIdSource {
  LEAGUE_EXTERNAL_ID_SOURCE_UNSPECIFIED  = 0;
  LEAGUE_EXTERNAL_ID_SOURCE_MLB_STATS_API = 1;
  LEAGUE_EXTERNAL_ID_SOURCE_RETROSHEET   = 2;
}

message LeagueExternalId {
  LeagueExternalIdSource source = 1;
  string value                  = 2;
}

message Division {
  string        division_id    = 1;
  string        conference_id  = 2;
  string        name           = 3;
  DateMessage   effective_from = 4;
  DateMessage   effective_to   = 5;  // unset = open
}

message Conference {
  string           conference_id  = 1;
  string           name           = 2;
  DateMessage      effective_from = 3;
  DateMessage      effective_to   = 4;  // unset = open
  repeated Division divisions     = 5;
}

message League {
  string                   league_id    = 1;
  string                   name         = 2;
  string                   abbreviation = 3;
  repeated Conference      conferences  = 4;
  repeated LeagueExternalId external_ids = 5;
}

message LeagueSummary {          // used by GetAllLeagues — no nested structure
  string                   league_id    = 1;
  string                   name         = 2;
  string                   abbreviation = 3;
  repeated LeagueExternalId external_ids = 4;
}

message DivisionDetail {         // used by GetDivisionById
  string      division_id    = 1;
  string      conference_id  = 2;
  string      league_id      = 3;
  string      name           = 4;
  DateMessage effective_from = 5;
  DateMessage effective_to   = 6;
}

// ── Command Request/Response Messages ────────────────────────────────────────

message RegisterLeagueRequest   { string name = 1; string abbreviation = 2; }
message RegisterLeagueResponse  { string league_id = 1; }

message AddConferenceRequest    { string league_id = 1; string name = 2; DateMessage effective_from = 3; }
message AddConferenceResponse   { string conference_id = 1; }

message AddDivisionRequest      { string league_id = 1; string conference_id = 2; string name = 3; DateMessage effective_from = 4; }
message AddDivisionResponse     { string division_id = 1; }

message RenameLeagueRequest     { string league_id = 1; string new_name = 2; }
message RenameLeagueResponse    {}

message RenameConferenceRequest { string league_id = 1; string conference_id = 2; string new_name = 3; }
message RenameConferenceResponse{}

message RenameDivisionRequest   { string league_id = 1; string division_id = 2; string new_name = 3; }
message RenameDivisionResponse  {}

message DeactivateConferenceRequest { string league_id = 1; string conference_id = 2; DateMessage effective_to = 3; }
message DeactivateConferenceResponse{}

message DeactivateDivisionRequest   { string league_id = 1; string division_id = 2; DateMessage effective_to = 3; }
message DeactivateDivisionResponse  {}

message AssignLeagueExternalIdRequest  { string league_id = 1; LeagueExternalIdSource source = 2; string value = 3; }
message AssignLeagueExternalIdResponse {}

message RemoveLeagueExternalIdRequest  { string league_id = 1; LeagueExternalIdSource source = 2; }
message RemoveLeagueExternalIdResponse {}

// ── Query Request/Response Messages ──────────────────────────────────────────

message GetLeagueByIdRequest         { string league_id = 1; }
message GetLeagueByIdResponse        { League league = 1; }

message GetLeagueByExternalIdRequest { LeagueExternalIdSource source = 1; string value = 2; }
message GetLeagueByExternalIdResponse{ League league = 1; }

message GetLeagueStructureOnRequest  { string league_id = 1; DateMessage as_of_date = 2; }
message GetLeagueStructureOnResponse { League league = 1; }  // conferences/divisions filtered to active-on-date

message GetAllLeaguesRequest         { bool include_inactive = 1; }
message GetAllLeaguesResponse        { repeated LeagueSummary leagues = 1; }

message GetDivisionByIdRequest       { string division_id = 1; }
message GetDivisionByIdResponse      { DivisionDetail division = 1; }
```

**`DateMessage`** is a shared proto type (`common/v1/date.proto`) already used by other services — contains `year`, `month`, `day` int fields. Use the existing `ProtoConverters.ToDateOnly()` / `ToProtoDate()` extension methods.

**`effective_to` in responses** — use an unset `DateMessage` (all-zero or absent) to represent a null/open value. `ProtoConverters` already has `ToProtoDateOrUnset()` for this pattern.

### Event Contracts (`Baseball.Contracts.League.Events`)

**`LeagueEventTypes.cs`**
```csharp
namespace Baseball.Contracts.League.Events;

public static class LeagueEventTypes
{
    public const string LeagueRegistered        = "league.registered";
    public const string ConferenceAdded         = "league.conference-added";
    public const string DivisionAdded           = "league.division-added";
    public const string LeagueRenamed           = "league.renamed";
    public const string ConferenceRenamed       = "league.conference-renamed";
    public const string DivisionRenamed         = "league.division-renamed";
    public const string ConferenceDeactivated   = "league.conference-deactivated";
    public const string DivisionDeactivated     = "league.division-deactivated";
    public const string LeagueExternalIdAssigned = "league.external-id-assigned";
    public const string LeagueExternalIdRemoved  = "league.external-id-removed";
}

public static class LeagueTopics
{
    public const string Leagues = "ref.baseball.leagues";
}
```

**`LeagueEvents.cs`** (10 records):
```csharp
public sealed record LeagueRegistered(
    Guid LeagueId, string Name, string Abbreviation,
    DateTimeOffset OccurredAt
) : IIntegrationEvent;

public sealed record ConferenceAdded(
    Guid LeagueId, Guid ConferenceId, string ConferenceName,
    DateOnly EffectiveFrom, DateTimeOffset OccurredAt
) : IIntegrationEvent;

public sealed record DivisionAdded(
    Guid LeagueId, Guid ConferenceId, Guid DivisionId, string DivisionName,
    DateOnly EffectiveFrom, DateTimeOffset OccurredAt
) : IIntegrationEvent;

public sealed record LeagueRenamed(
    Guid LeagueId, string OldName, string NewName,
    DateTimeOffset OccurredAt
) : IIntegrationEvent;

public sealed record ConferenceRenamed(
    Guid LeagueId, Guid ConferenceId, string OldName, string NewName,
    DateTimeOffset OccurredAt
) : IIntegrationEvent;

public sealed record DivisionRenamed(
    Guid LeagueId, Guid ConferenceId, Guid DivisionId, string OldName, string NewName,
    DateTimeOffset OccurredAt
) : IIntegrationEvent;

public sealed record ConferenceDeactivated(
    Guid LeagueId, Guid ConferenceId, DateOnly EffectiveTo,
    DateTimeOffset OccurredAt
) : IIntegrationEvent;

public sealed record DivisionDeactivated(
    Guid LeagueId, Guid ConferenceId, Guid DivisionId, DateOnly EffectiveTo,
    DateTimeOffset OccurredAt
) : IIntegrationEvent;

public sealed record LeagueExternalIdAssigned(
    Guid LeagueId, string Source, string Value,
    DateTimeOffset OccurredAt
) : IIntegrationEvent;

public sealed record LeagueExternalIdRemoved(
    Guid LeagueId, string Source,
    DateTimeOffset OccurredAt
) : IIntegrationEvent;
```

---

## Infrastructure Layer

### Database

DB name: **`baseball_leagues`**

### Persistence Models

```
LeaguePersistenceModel
├── Id               (Guid, PK)
├── Name             (string)
├── Abbreviation     (string)
├── Conferences      (ICollection<ConferencePersistenceModel>)
└── ExternalIds      (ICollection<LeagueExternalIdPersistenceModel>)

ConferencePersistenceModel
├── Id               (Guid, PK)
├── LeagueId         (Guid, FK → leagues)
├── Name             (string)
├── EffectiveFrom    (DateOnly)
├── EffectiveTo      (DateOnly?)
└── Divisions        (ICollection<DivisionPersistenceModel>)

DivisionPersistenceModel
├── Id               (Guid, PK)
├── ConferenceId     (Guid, FK → conferences)
├── LeagueId         (Guid, redundant but denormalized for GetDivisionById)
├── Name             (string)
├── EffectiveFrom    (DateOnly)
└── EffectiveTo      (DateOnly?)

LeagueExternalIdPersistenceModel
├── Id               (Guid, PK)  -- surrogate; same pattern as other services
├── LeagueId         (Guid, FK → leagues)
├── Source           (int, maps to LeagueExternalIdSource enum)
└── Value            (string)

OutboxMessagePersistenceModel   -- identical schema to all other services
```

**Denormalized `LeagueId` on `DivisionPersistenceModel`** enables `GetDivisionById` to return `(DivisionId, ConferenceId, LeagueId, ...)` in a single table scan without joining to the `conferences` table. The mapper must keep it in sync.

### EF Indexes

```csharp
// leagues
HasIndex(l => l.Abbreviation).IsUnique();

// conferences
HasIndex(c => new { c.LeagueId, c.EffectiveFrom });
HasIndex(c => c.LeagueId).HasFilter("effective_to IS NULL")
    .HasDatabaseName("ix_conferences_league_open");  // fast "current structure" lookup

// divisions
HasIndex(d => new { d.ConferenceId, d.EffectiveFrom });
HasIndex(d => d.ConferenceId).HasFilter("effective_to IS NULL")
    .HasDatabaseName("ix_divisions_conference_open");
HasIndex(d => d.LeagueId);  // for bulk load when reconstructing league aggregate

// league_external_ids
HasIndex(e => new { e.Source, e.Value }).IsUnique();
HasIndex(e => e.LeagueId);

// outbox_messages (standard)
HasIndex(o => o.ProcessedAt).HasFilter("processed_at IS NULL");
```

### Mapper / Rehydrator notes

**`LeagueMapper`** — on `UpdateAsync`, reconcile all three child collections (`conferences`, `divisions` via conference navigation, `external_ids`). EF tracks changes automatically once collections are repopulated by clearing and re-adding. Division persistence models must keep `LeagueId` in sync.

**`LeagueRehydrator`** — reconstruct using `League.Rehydrate(...)`, building nested `Conference` and `Division` domain entities from their persistence counterparts. Map each persistence model → domain entity using the builder/factory the domain exposes.

**No separate `DivisionRepository`** — divisions are never loaded or saved outside the league aggregate. `GetDivisionById` is a read-side projection (query directly against `DivisionPersistenceModel` via `ILeagueDbQueryContext`), not a repository operation.

---

## Presentation Layer

### gRPC Services

Two services: `LeagueCommandGrpcService` and `LeagueQueryGrpcService`. Both follow the same structure as `PlayerCommandGrpcService` / `PlayerQueryGrpcService`.

### Translators

`LeagueTranslator` — maps `LeaguePersistenceModel` (with `Conference` and `Division` navigations eagerly loaded) → `League` proto message.

`ConferenceTranslator` — maps `ConferencePersistenceModel` + its divisions → `Conference` proto.

`DivisionTranslator` — maps `DivisionPersistenceModel` → `Division` proto.

### `GetLeagueStructureOn` implementation

The gRPC handler for this query works directly against `ILeagueDbQueryContext`:

```csharp
var league = await _context.Leagues
    .AsNoTracking()
    .Include(l => l.Conferences
        .Where(c => c.EffectiveFrom <= date && (c.EffectiveTo == null || c.EffectiveTo > date)))
    .ThenInclude(c => c.Divisions
        .Where(d => d.EffectiveFrom <= date && (d.EffectiveTo == null || d.EffectiveTo > date)))
    .Include(l => l.ExternalIds)
    .FirstOrDefaultAsync(l => l.Id == leagueId, ct);
```

EF Core 10 supports filtered includes. This single query returns the date-filtered hierarchy without post-processing. Verify EF translates the filtered includes correctly; fall back to a raw SQL projection if the generated SQL is inefficient.

### `GetDivisionById` implementation

Direct query against `divisions` table — does not load the league aggregate:

```csharp
var division = await _context.Divisions
    .AsNoTracking()
    .FirstOrDefaultAsync(d => d.Id == divisionId, ct);
```

Return `DivisionDetail` (not `Division` within `Conference` within `League`) — the flat response type is intentional.

---

## Performance Notes

**`GetLeagueStructureOn` is the hot path** — the Season Service calls it at schedule time to validate league structure. Use the partial index `ix_conferences_league_open` for the common "current structure" case (where `asOfDate` is today or close to today — `EffectiveTo == null` conferences).

For historical date queries, the `(league_id, effective_from)` compound index enables an efficient range scan:

```sql
WHERE league_id = $1 AND effective_from <= $2 AND (effective_to IS NULL OR effective_to > $2)
```

No full table scan required for a given league.

---

## Open Questions / Design Decisions Made

| Decision | Choice | Reason |
|---|---|---|
| Conference/division temporal model | Single lifespan per entity (not multiple sequential periods) | A deactivated conference is gone; a "new" activation would be a new entity with a new ID |
| Future-dated deactivations | Allowed | League restructuring is pre-announced |
| Cascade deactivation | Aggregate auto-deactivates child divisions | Simpler caller API; aggregate enforces the invariant |
| Division flat lookup | Denormalize `league_id` on `divisions` table | Avoids join to conferences on `GetDivisionById` |
| No conference-level aggregate | Conferences live inside League aggregate | Structural queries always need the full hierarchy; no edit concurrency concern at MiLB scale is premature |
| `GetLeagueStructureOn` filtering | Filtered EF includes + fallback to raw SQL | EF 10 supports it; verify translation |
| League name mutability | Mutable (no temporal periods, just events) | League names almost never change; event log provides audit trail |
