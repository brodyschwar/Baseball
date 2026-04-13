# CLAUDE.md — Stadium Service

The canonical source of truth for baseball stadium identity and physical characteristics. Owns the persistent facts about a ballpark — its location, structure, playing surface, dimensions, and operational lifecycle — that feed park-factor and environment-aware prediction models. Read-heavy reference service; the primary contract it fulfills for downstream services is "given a `StadiumId`, what are this park's physical attributes, and was it operational on a given date?"

Out of scope: game schedules (Season Service), weather data (future service), game-day operational state (ballpark open/closed on a specific game, future service), pricing, concessions.

---

## Architecture

**Clean Architecture + DDD + CQRS**, per the repo-wide conventions in the root `CLAUDE.md`. Dependency rule: Presentation → Application → Domain (zero framework refs). Infrastructure depends on Application abstractions only.

**Tech stack:** .NET 10, gRPC (`Grpc.AspNetCore`) + JSON transcoding (`Microsoft.AspNetCore.Grpc.JsonTranscoding`), PostgreSQL via EF Core 10 (Npgsql), `ErrorOr`, `FluentValidation`, Serilog. In-house CQRS dispatcher (no MediatR). Outbox → Kafka via `OutboxPollingPublisher`.

**No auth, no multi-tenancy.** Interceptor chain is `ExceptionMappingInterceptor` only.

**Ports:**

| Endpoint | URL | Protocol |
|---|---|---|
| gRPC | `http://localhost:5400` | HTTP/2 |
| REST / JSON transcoding | `http://localhost:5401` | HTTP/1.1 |

See root CLAUDE.md → *Kestrel endpoint configuration* for the dual-endpoint rationale.

Use `PlayerService` as the reference implementation for layer structure, persistence conventions, and outbox wiring. Use `TeamService` for the external-ID pattern. Unlike both of those services, StadiumService has no alias ledger and no temporal identity periods — it is a simpler aggregate.

---

## Domain Model

### The core design challenge: lifecycle vs. mutability

A stadium is a physical building at a fixed location. It opens, operates for decades, and eventually closes. Several of its attributes are **fixed at construction** and can never legitimately change: location, orientation, elevation, roof type, and opening date. Others can legitimately change over time: name (naming-rights deals), playing surface, capacity (after renovations), and dimensions (after fence moves).

**The key design question is: should attribute changes be modeled temporally (like `TeamIdentityPeriod`) or as simple mutable fields?**

Concretely, a prediction model building park factors for a 1990 game at Candlestick Park needs to know that in 1990 the surface was natural grass, not that it was replaced with FieldTurf in 2003. Surface changes can materially affect run environment (turf is faster, induces more singles, suppresses extra-base hits). Similarly, outfield dimensions change after fence moves — the 2010 Yankee Stadium LF dimension differs from the 1923 original.

However, the stadium lifecycle in CLAUDE.md (root) specifies `UpdateStadiumAttributes` as a simple mutation raising a single `StadiumAttributesUpdated` event — no temporal periods. Given the pre-production posture ("breaking changes are cheap, prefer the correct domain model"), we **do model mutable attributes as simple fields** for the initial implementation, with the explicit acceptance that this loses intra-lifetime history. A `StadiumAttributesUpdated` event is emitted on every change, so downstream read models can maintain their own history from the event stream if needed.

**Immutable attributes** (set at registration, never changed by any command):
- `Location` (city, state/region, country)
- `OpenedOn` (opening date)
- `Type` (roof structure — fixed at construction)
- `Orientation` (home plate compass direction — fixed at construction)
- `Elevation` (feet above sea level — a property of the site, not the building)

**Mutable attributes** (changed by `UpdateStadiumAttributes`):
- `Name` — naming-rights deals change frequently
- `PlayingSurface` — renovations replace natural grass with turf or vice versa
- `Capacity` — upper-deck closures, seat removals, renovations
- `Dimensions` — outfield fence moves

**Lifecycle attributes** (changed by `CloseStadium`):
- `ClosedOn` — `null` means currently active

This split reflects real-world semantics: if the location or orientation of a ballpark changes, it is a different ballpark, not the same one with updated attributes.

### Aggregate: `Stadium` (root)

```
Stadium (AggregateRoot<StadiumId>)
├── Name           (string)              — mutable
├── Location       (Location)            — immutable after registration
├── OpenedOn       (DateOnly)            — immutable after registration
├── ClosedOn       (DateOnly?)           — null = still active; set by CloseStadium
├── Type           (StadiumType)         — immutable after registration
├── Orientation    (StadiumOrientation)  — immutable after registration
├── PlayingSurface (PlayingSurfaceType)  — mutable
├── Elevation      (int)                 — feet above sea level; immutable after registration
├── Capacity       (int?)                — nullable; mutable
├── Dimensions     (FieldDimensions?)    — nullable value object; mutable
└── ExternalIds    (collection of StadiumExternalId value objects)
```

There is no child-entity collection for identity history or aliases. The aggregate is flat: a root with one embedded value object collection (`ExternalIds`).

**Why `Elevation` is immutable:** Elevation is a property of the *land*, not the building. It cannot change without the stadium being a different physical structure at a different site. Elevation is the most load-bearing park-factor input in prediction models (Coors Field at 5,280 ft vs. Petco Park at sea level is a ~30% difference in expected home runs). It is never "corrected" in operation — only potentially refined if the original recorded value was a data-entry error. Treat corrections as a direct DB fix during this pre-production phase.

**Why `Type` and `Orientation` are immutable:** Roof structure and compass orientation are architectural decisions made during construction. Neither has ever changed mid-life for a major-league ballpark in MLB history. Allowing mutation would be misleading — it would suggest these are operational parameters rather than physical constants.

### Value object: `Location`

```
Location (ValueObject)
├── City     (string, required)           — "Denver", "San Francisco"
├── State    (string?, optional)          — "CO", "CA"; null for international parks (NPB, KBO)
└── Country  (string, required)           — "USA", "Japan", "South Korea"
```

`Country` is required because this service tracks stadiums across multiple leagues including NPB and KBO. `State` is optional to accommodate international venues where a state/province equivalent may not apply or is not meaningful.

Location is stored as three flat columns on the `stadiums` table — not a separate table or EF owned type navigation. This avoids the complexity of EF owned-type nullable handling and keeps the mapper straightforward: decompose on write, reconstruct on read.

### Value object: `FieldDimensions`

```
FieldDimensions (ValueObject)
├── LeftField    (int, required)   — feet from home plate to left field foul pole
├── LeftCenter   (int?, optional)  — feet; null if not recorded
├── Center       (int, required)   — feet to deepest center field point
├── RightCenter  (int?, optional)  — feet; null if not recorded
└── RightField   (int, required)   — feet from home plate to right field foul pole
```

`FieldDimensions` is nullable on the aggregate root — many historical stadiums have no recorded dimensions. Within a non-null `FieldDimensions`, `LeftField`, `Center`, and `RightField` are always required; `LeftCenter` and `RightCenter` are optional (many parks have no intermediate power-alley markers in historical records).

**Why value object, not a child entity:** Dimensions are always read and written atomically with the stadium. There is no case where a prediction model queries dimensions independently of the stadium. The `UpdateStadiumAttributes` command replaces the entire `FieldDimensions` value in one operation — there is no partial-field update.

**Persistence:** Five nullable `INT` columns on the `stadiums` table (`dimensions_left_field`, `dimensions_left_center`, `dimensions_center`, `dimensions_right_center`, `dimensions_right_field`). All five being `NULL` means no dimensions recorded. If any of `left_field`, `center`, or `right_field` is non-null, all three must be non-null (enforced in rehydration: if the three required fields are partially null, rehydration fails with a data-integrity error rather than silently constructing a malformed value object).

**Validation:** All non-null dimension values must be positive integers. Beyond that, the service does not enforce physical plausibility bounds (e.g., "LF must be < 500 feet") — those are soft constraints that would reject valid edge cases in historical data. The prediction layer is responsible for flagging outliers.

### Value object: `StadiumExternalId`

```
StadiumExternalId (ValueObject)
├── Source  (StadiumExternalIdSource enum)
└── Value   (string)
```

**`StadiumExternalIdSource` enum (v1):** `MlbStatsApi`, `Retrosheet`.

- `MlbStatsApi` — numeric venue ID from the MLB Stats API (e.g., "31" for Fenway Park).
- `Retrosheet` — Retrosheet park code (e.g., "BOS07" for Fenway).

Uniqueness: `(Source, Value)` is globally unique across all stadiums. Enforced by unique index + Application-layer conflict check on assignment, identical pattern to `TeamExternalId`.

### Value object: `StadiumId`

Standalone GUID, `record struct StadiumId(Guid Value)`. Minted via `StadiumId.New()`; rehydrated via `StadiumId.FromGuid(Guid)`.

---

## Enums

### `StadiumType`

```
StadiumType
├── OpenAir           — no roof; fully exposed to weather
├── FixedRoof         — permanent enclosed roof; climate-controlled interior
└── RetractableRoof   — roof opens and closes; may play in either condition on a given date
```

`StadiumType` is a primary input for weather-sensitive prediction features. An `OpenAir` park in April in Chicago is a fundamentally different run environment from a climate-controlled `FixedRoof` dome. `RetractableRoof` parks operate in either state; game-day roof status is not owned by this service (out of scope).

### `StadiumOrientation`

```
StadiumOrientation
├── N, NE, E, SE, S, SW, W, NW  — home plate compass direction (8 cardinal/intercardinal points)
```

Orientation captures the direction a batter faces when standing at home plate. This is relevant for sun/shadow modeling: afternoon games at a south-facing park (batter faces south, sun is high behind the pitcher) produce different visibility conditions than a west-facing park at 4 pm (batter faces the setting sun). Wind direction relative to park orientation also affects trajectory models. Eight points is sufficient granularity for prediction models; recording sub-point precision (e.g., "SSW") is not justified.

### `PlayingSurfaceType`

```
PlayingSurfaceType
├── NaturalGrass   — natural turf; slower ground balls, more field variation
├── ArtificialTurf — synthetic carpet; faster ground balls, truer bounces
└── Hybrid         — natural grass reinforced with synthetic fibers (e.g., Desso GrassMaster)
```

`Hybrid` systems are increasingly common in modern MLB ballparks. They play significantly closer to natural grass than traditional AstroTurf, but still warrant a distinct category because their properties are measurably different from pure natural grass.

---

## Identity Resolution

Stadium identity resolution is **deterministic only** — there is no fuzzy name search. Unlike Team or Player, stadiums are not typically referenced by free-form name in data feeds; ingestion pipelines use structured stadium IDs from their source system.

`GetStadiumByExternalId(source, value)` → `StadiumId` is the single resolution path. Deterministic lookup via the `StadiumExternalIdSource` + value key against the `stadium_external_ids` table.

**No alias ledger.** Stadium names (Candlestick Park, 3Com Park, Monster Park, all referring to the same physical structure) are handled at the ingestion layer by maintaining `StadiumExternalId` entries that map all known source-system IDs to the canonical `StadiumId`. The stadium's `Name` field holds the current marketing/operational name; historical names are not tracked in the domain model (see Design Decisions).

---

## Use Cases

### Commands

| Command | Notes |
|---|---|
| `RegisterStadium` | All fields: `name`, `location`, `openedOn`, `type`, `orientation`, `playingSurface`, `elevation`, `capacity?`, `dimensions?`, `initialExternalIds?`. Raises `StadiumRegistered`. |
| `UpdateStadiumAttributes` | `(stadiumId, name?, playingSurface?, capacity?, dimensions?)`. At least one field must differ from the current state. Cannot change immutable fields (`Location`, `OpenedOn`, `Type`, `Orientation`, `Elevation`) — those fields are simply absent from this command. Raises `StadiumAttributesUpdated`. |
| `CloseStadium` | `(stadiumId, closedOn)`. Invariants: `closedOn > openedOn`; stadium must not already be closed. Raises `StadiumClosed`. |
| `AssignStadiumExternalId` | `(stadiumId, source, value)`. Conflict if `(source, value)` already exists on any other stadium. Idempotent if the exact `(source, value)` pair already exists on *this* stadium. Raises `StadiumExternalIdAssigned`. |
| `RemoveStadiumExternalId` | `(stadiumId, source)`. Idempotent if the source is not currently assigned. Raises `StadiumExternalIdRemoved`. |

**`RegisterStadium` invariants:**
- `name` is non-empty; max 200 chars.
- `location.city` and `location.country` are non-empty.
- `openedOn` must be a plausible date (not in the far future; enforced at presentation layer via FluentValidation).
- `elevation` must be `>= -1400` (Dead Sea floor is ~−430 m; allowing some buffer for future edge cases) and `<= 15000` (well above any inhabited human structure). These are sanity bounds, not precise physics constraints.
- `capacity`, if provided, must be positive.
- `dimensions`, if provided: `leftField`, `center`, and `rightField` must be positive; `leftCenter` and `rightCenter`, if provided, must be positive.
- `initialExternalIds`: no duplicate `Source` values within the registration call.

**`UpdateStadiumAttributes` invariants:**
- At least one of `name`, `playingSurface`, `capacity`, `dimensions` must be provided.
- `name`, if provided, must be non-empty.
- `capacity`, if provided, must be positive. Passing `null` explicitly is permitted and clears the capacity value (e.g., if a previously recorded capacity is now known to be inaccurate and no reliable figure exists).
- `dimensions`, if provided, must satisfy the same constraints as `RegisterStadium.dimensions`. Passing `null` explicitly is permitted and clears the dimensions value.
- No restriction on calling `UpdateStadiumAttributes` on a closed stadium — data corrections against historical stadiums are a legitimate use case.

**`CloseStadium` invariants:**
- `closedOn` must be strictly after `openedOn`. A stadium cannot close before it opens.
- Stadium must not already have a `ClosedOn` value. Once closed, a stadium is closed permanently. (If a stadium temporarily closes for renovation and reopens, it is a new operational period — model this as a new stadium entry or, more pragmatically during pre-production, simply clear `ClosedOn` directly via a migration if needed.)

### Queries

| Query | Notes |
|---|---|
| `GetStadiumById(StadiumId)` | Full stadium snapshot including all ExternalIds. |
| `GetStadiumsByIds(IEnumerable<StadiumId>)` | Batch hydration for Season Service resolving multiple stadiums in a schedule. Single query with `WHERE id = ANY(@ids)`. |
| `GetStadiumByExternalId(source, value)` | Returns `StadiumId` (not the full aggregate) — used by ingestion pipelines to resolve to a canonical ID. |
| `WasStadiumActiveOn(StadiumId, DateOnly)` | Returns `bool`. Active if `openedOn <= date AND (closedOn IS NULL OR closedOn > date)`. **Does not load the full aggregate** — projection query selecting only `opened_on` and `closed_on`. This is the hot read path for Season Service validation when scheduling a game. |
| `GetAllStadiums(includeClosedStadiums?)` | Returns summary list (no ExternalIds). Defaults to active-only (`closedOn IS NULL`). |
| `GetStadiumAttributesOn(StadiumId, DateOnly)` | Returns the stadium's physical attributes (name, location, type, orientation, surface, elevation, capacity, dimensions) if the stadium was active on the given date. Returns `Error.NotFound` if the stadium did not exist or was not active on that date. **Does not track intra-lifetime history** — the current record is returned for any date within the operational period; the `StadiumAttributesUpdated` event stream carries the raw material to reconstruct point-in-time history externally if needed. Implemented as a projection query: check activity first, load attributes only if active. |

**`WasStadiumActiveOn` implementation note:** This query is called by the Season Service for every `ScheduleGame` command. Implement it as a dedicated `IQueryHandler` in Infrastructure using a projection query — never load the full stadium aggregate for this path:

```sql
SELECT opened_on, closed_on
FROM stadiums
WHERE id = @stadiumId
```

Active check: `model.OpenedOn <= date && (model.ClosedOn == null || model.ClosedOn > date)`.

Note the semantics: a stadium opened on 1962-04-10 **is** active on 1962-04-10. A stadium closed on 2019-09-26 is **not** active on 2019-09-26 (the half-open interval `[OpenedOn, ClosedOn)` means ClosedOn is the first day it is no longer active). This matches how the Season Service uses it: a game scheduled for `ClosedOn` day would be on the closing day itself — which is after the last operational day — so it is correctly rejected.

---

## Domain Events

**Outbox topic:** `ref.baseball.stadiums`. **Partition key:** `StadiumId`.

| Event | Discriminator |
|---|---|
| `StadiumRegistered` | `stadium.registered` |
| `StadiumAttributesUpdated` | `stadium.attributes-updated` |
| `StadiumClosed` | `stadium.closed` |
| `StadiumExternalIdAssigned` | `stadium.external-id-assigned` |
| `StadiumExternalIdRemoved` | `stadium.external-id-removed` |

**`StadiumRegistered` payload:** full snapshot — all fields at registration time including the initial `ExternalIds`.

**`StadiumAttributesUpdated` payload:** must include **both old and new values** for all mutable fields, plus which fields actually changed. Downstream read models (and future prediction-feature pipelines) subscribe to this event to keep their park-factor inputs current. An update that changes only the marketing name carries `oldName`/`newName` with surface/capacity/dimensions deltas as `null`. This lets consumers cheaply determine whether an update is relevant to their use case (ignore pure name changes for park-factor purposes).

**`StadiumClosed` payload:** `(stadiumId, closedOn, openedOn)`. Including `openedOn` lets consumers compute the operational lifespan without a second lookup.

**`StadiumExternalIdAssigned` payload:** `(stadiumId, source, value)`.

**`StadiumExternalIdRemoved` payload:** `(stadiumId, source, removedValue)`. Including `removedValue` lets consumers invalidate their caches keyed by that external ID.

---

## Invariants

- `Name` is non-empty at all times.
- `Location.City` and `Location.Country` are non-empty at all times.
- `Elevation` is within `[-1400, 15000]` feet.
- `Capacity`, when present, is positive.
- `Dimensions`, when present: `LeftField`, `Center`, and `RightField` are positive; `LeftCenter` and `RightCenter`, when present, are positive.
- `ClosedOn`, when present, is strictly after `OpenedOn`.
- `(Source, Value)` on `StadiumExternalId` is globally unique. Enforced by unique index + Application-layer conflict check.
- No duplicate `Source` values within a single stadium's `ExternalIds` collection.
- Immutable fields (`Location`, `OpenedOn`, `Type`, `Orientation`, `Elevation`) are set exactly once at registration and never modified by any command handler.

Invariant violations throw `DomainException`. Expected failures (not found, conflict, validation) flow through `ErrorOr` and never throw.

---

## Domain Errors

```
StadiumDomainErrors
├── AlreadyClosed               — CloseStadium called on an already-closed stadium
├── ClosingDateNotAfterOpeningDate — closedOn must be strictly after openedOn
├── ExternalIdSourceAlreadyAssigned(source)  — source already has a value on this stadium
├── ExternalIdSourceNotFound(source)         — RemoveStadiumExternalId on a source not assigned
├── NameCannotBeEmpty           — UpdateStadiumAttributes name validation
├── CapacityMustBePositive      — capacity <= 0
└── InvalidDimensions           — any required dimension field is <= 0
```

---

## Persistence Notes

### Tables

```
stadiums                — aggregate root + all flat attributes; one row per stadium
stadium_external_ids    — (stadium_id, source) compound PK; global (source, value) unique index
outbox_messages         — outbox pattern; (id) PK; partial index on processed_at IS NULL
```

**`Location` and `FieldDimensions` are stored as flat columns on `stadiums`**, not in separate tables or EF owned-type navigations. Rationale:

1. **No independent querying.** Neither Location nor FieldDimensions is ever queried independently of the parent stadium. There is no "find all stadiums at this elevation" or "find all stadiums with LF < 330" query in the current spec. If such queries emerge, add dedicated indexes at that point.
2. **Avoids owned-type nullable complexity.** EF Core owned-type navigation nullability has evolved significantly across versions and involves subtle behaviors (required navigation vs. optional, table splitting vs. owned). Flat columns with mapper decomposition are simpler and more predictable.
3. **Mapper decomposition is straightforward.** `stadium.Location.City` → `model.LocationCity`. No nested object graph to track.

### Persistence Models

```
StadiumPersistenceModel
├── Id                      Guid
├── Name                    string
├── LocationCity            string
├── LocationState           string?
├── LocationCountry         string
├── OpenedOn                DateOnly
├── ClosedOn                DateOnly?
├── Type                    int              (StadiumType enum value)
├── Orientation             int              (StadiumOrientation enum value)
├── PlayingSurface          int              (PlayingSurfaceType enum value)
├── Elevation               int
├── Capacity                int?
├── DimensionsLeftField     int?
├── DimensionsLeftCenter    int?
├── DimensionsCenter        int?
├── DimensionsRightCenter   int?
├── DimensionsRightField    int?
└── ExternalIds             List<StadiumExternalIdPersistenceModel>

StadiumExternalIdPersistenceModel
├── StadiumId   Guid        (FK to stadiums.id)
├── Source      int         (StadiumExternalIdSource enum value)
└── Value       string
```

### EF Core Configuration

`StadiumConfiguration`:
- `ToTable("stadiums")`
- `HasKey(s => s.Id)`
- `HasMany(s => s.ExternalIds).WithOne().HasForeignKey(e => e.StadiumId).OnDelete(DeleteBehavior.Cascade)`
- Indexes: partial index `WHERE closed_on IS NULL` for active-stadium queries; index on `opened_on` for date-range filtering.

`StadiumExternalIdConfiguration`:
- `ToTable("stadium_external_ids")`
- `HasKey(e => new { e.StadiumId, e.Source })`
- `HasIndex(e => new { e.Source, e.Value }).IsUnique()` — global cross-stadium uniqueness.

### Indexes

| Table | Index | Purpose |
|---|---|---|
| `stadiums` | `(id)` PK | Primary lookup |
| `stadiums` | Partial `WHERE closed_on IS NULL` | Active-stadium filter in `GetAllStadiums` |
| `stadiums` | `(opened_on)` | Rare; included defensively for future date-range queries |
| `stadium_external_ids` | `(stadium_id, source)` PK | Compound PK; implicit index |
| `stadium_external_ids` | `(source, value)` UNIQUE | Cross-aggregate uniqueness; primary lookup for `GetStadiumByExternalId` |
| `outbox_messages` | `(id)` PK | — |
| `outbox_messages` | Partial `WHERE processed_at IS NULL` | Outbox polling scan |

No `pg_trgm` extension or GIN index — StadiumService has no fuzzy name resolution.

### Mapper (`StadiumMapper`)

`Domain → Persistence` on save. Flat fields are a direct copy. `FieldDimensions?` decomposes to five nullable int columns. `Location` decomposes to three columns. Enum fields store as `int`.

External IDs use reconciliation: remove entries whose `Source` is no longer in the domain collection, add entries whose `Source` is new. No updates needed since `Value` is the only non-key field and changing a value on an existing source is modeled as remove + assign.

### Rehydrator (`StadiumRehydrator`)

`Persistence → Domain` via `Stadium.Rehydrate(...)`. Reconstructs `Location` value object from three flat columns. Reconstructs `FieldDimensions?`: if `DimensionsLeftField`, `DimensionsCenter`, and `DimensionsRightField` are all non-null, construct `FieldDimensions`; otherwise `null`. Reconstruction must fail with a `DomainException` if *any one* of the three required dimension columns is non-null while another required column is null — that is a data integrity error, not a valid "partially recorded" state.

### DbContext

`StadiumDbContext` implements `IStadiumDbContext` (write: `DbSet<T>` + `SaveChangesAsync`) and `IStadiumDbQueryContext` (read: `IQueryable<T>`, effectively `AsNoTracking`). Query handlers depend on `IStadiumDbQueryContext` exclusively. Command handlers route through the repository and unit of work, which use `IStadiumDbContext`.

`OnModelCreating` does **not** call `HasPostgresExtension("pg_trgm")` — no fuzzy search in this service.

**Database name:** `baseball_stadiums`. Add to `docker-compose.yml` postgres init scripts.

---

## gRPC Surface (Baseball.Contracts)

The proto and event contracts live in `Baseball.Contracts/protos/stadium/v1/stadium_service.proto` and `Baseball.Contracts.Stadium.Events`. Neither exists yet; they must be created and published before the Presentation layer can be implemented.

### Proto services

**`StadiumQueryService`** (read, open):
- `GetStadiumById(GetStadiumByIdRequest) returns (GetStadiumByIdResponse)`
- `GetStadiumsByIds(GetStadiumsByIdsRequest) returns (GetStadiumsByIdsResponse)` — batch
- `GetStadiumByExternalId(GetStadiumByExternalIdRequest) returns (GetStadiumByExternalIdResponse)` — returns `StadiumId` only
- `WasStadiumActiveOn(WasStadiumActiveOnRequest) returns (WasStadiumActiveOnResponse)` — returns `bool`
- `GetAllStadiums(GetAllStadiumsRequest) returns (GetAllStadiumsResponse)` — `include_closed_stadiums` bool flag
- `GetStadiumAttributesOn(GetStadiumAttributesOnRequest) returns (GetStadiumAttributesOnResponse)` — returns `StadiumAttributes` message (name, location, type, orientation, surface, elevation, capacity, dimensions); NOT_FOUND if stadium doesn't exist or wasn't active on that date

**`StadiumCommandService`** (write, authenticated):
- `RegisterStadium(RegisterStadiumRequest) returns (RegisterStadiumResponse)` — returns `StadiumId`
- `UpdateStadiumAttributes(UpdateStadiumAttributesRequest) returns (UpdateStadiumAttributesResponse)` — uses `google.protobuf.StringValue` / `google.protobuf.Int32Value` for optional fields; `null` field means "do not change" (except `capacity` and `dimensions` where `null` explicitly clears)
- `CloseStadium(CloseStadiumRequest) returns (CloseStadiumResponse)`
- `AssignStadiumExternalId(AssignStadiumExternalIdRequest) returns (AssignStadiumExternalIdResponse)`
- `RemoveStadiumExternalId(RemoveStadiumExternalIdRequest) returns (RemoveStadiumExternalIdResponse)`

### `UpdateStadiumAttributes` proto field convention

The update command has optional mutable fields where absence means "no change" and explicit null means "clear the value" (for `capacity` and `dimensions` specifically). In proto3, use wrapper types:

```protobuf
message UpdateStadiumAttributesRequest {
  string stadium_id = 1;
  google.protobuf.StringValue name = 2;          // absent = no change
  optional PlayingSurfaceType playing_surface = 3; // absent = no change
  google.protobuf.Int32Value capacity = 4;        // absent = no change; null wrapper = clear
  FieldDimensions dimensions = 5;                  // absent = no change; null message = clear
  bool clear_capacity = 6;                        // explicit clear flag for capacity
  bool clear_dimensions = 7;                      // explicit clear flag for dimensions
}
```

Alternatively, use a `FieldMask` approach. **Decide on the convention in the Contracts PR before implementing the Presentation layer** — do not let the proto shape drift from the domain command.

### Key proto message types

```protobuf
message Stadium {
  string stadium_id = 1;
  string name = 2;
  Location location = 3;
  string opened_on = 4;         // ISO-8601 date
  string closed_on = 5;         // ISO-8601 date; empty = still active
  StadiumType type = 6;
  StadiumOrientation orientation = 7;
  PlayingSurfaceType playing_surface = 8;
  int32 elevation = 9;
  google.protobuf.Int32Value capacity = 10;
  FieldDimensions dimensions = 11;          // null if not recorded
  repeated StadiumExternalId external_ids = 12;
}

message StadiumSummary {
  string stadium_id = 1;
  string name = 2;
  Location location = 3;
  string opened_on = 4;
  string closed_on = 5;          // empty = still active
  StadiumType type = 6;
}
```

`StadiumSummary` is used in `GetAllStadiums` — no dimensions, no external IDs, no physical details. The Season Service and ingestion pipelines that need full details will call `GetStadiumById` or `GetStadiumsByIds`.

### Event contracts (`Baseball.Contracts.Stadium.Events`)

Add to `Baseball.Contracts` (equivalent to `PlayerEventTypes.cs` / `TeamEventTypes.cs` pattern):

```csharp
// StadiumEventTypes.cs
public static class StadiumEventTypes
{
    public const string StadiumRegistered         = "stadium.registered";
    public const string StadiumAttributesUpdated  = "stadium.attributes-updated";
    public const string StadiumClosed             = "stadium.closed";
    public const string StadiumExternalIdAssigned = "stadium.external-id-assigned";
    public const string StadiumExternalIdRemoved  = "stadium.external-id-removed";
}

public static class StadiumTopics
{
    public const string Stadiums = "ref.baseball.stadiums";
}
```

---

## Project Layout

```
StadiumService/
├── Domain/
│   ├── Stadium/
│   │   ├── Stadium.cs                        — AggregateRoot<StadiumId>
│   │   └── StadiumDomainErrors.cs
│   ├── ValueObjects/
│   │   ├── StadiumId.cs
│   │   ├── Location.cs
│   │   ├── FieldDimensions.cs
│   │   └── StadiumExternalId.cs
│   ├── Enums/
│   │   ├── StadiumType.cs
│   │   ├── StadiumOrientation.cs
│   │   ├── PlayingSurfaceType.cs
│   │   └── StadiumExternalIdSource.cs
│   ├── Events/
│   │   ├── StadiumRegistered.cs
│   │   ├── StadiumAttributesUpdated.cs
│   │   ├── StadiumClosed.cs
│   │   ├── StadiumExternalIdAssigned.cs
│   │   └── StadiumExternalIdRemoved.cs
│   ├── AggregateRoot.cs
│   ├── Entity.cs
│   ├── DomainException.cs
│   ├── IDomainEvent.cs
│   └── OutboxEventTypeAttribute.cs
├── Application/
│   ├── Abstractions/
│   │   ├── Messaging/          — ICommand, IQuery, ICommandHandler, IQueryHandler
│   │   └── Repositories/       — IRepository<TAggregate, TId>, IUnitOfWork
│   ├── Commands/
│   │   ├── RegisterStadium/
│   │   ├── UpdateStadiumAttributes/
│   │   ├── CloseStadium/
│   │   ├── AssignStadiumExternalId/
│   │   └── RemoveStadiumExternalId/
│   ├── Queries/
│   │   └── Stadium/
│   │       ├── FindStadiumByExternalId/    — cross-service identity resolution query
│   │       └── WasStadiumActiveOn/         — cross-service lifecycle query
│   ├── Mappers/
│   │   └── StadiumOutboxEventMapper.cs
│   └── DependencyInjection.cs
├── Infrastructure/
│   ├── Abstractions/           — IMapper, IRehydrator, IStadiumDbContext, IStadiumDbQueryContext, etc.
│   ├── Persistence/
│   │   ├── StadiumDbContext.cs
│   │   ├── StadiumDbContextDesignTimeFactory.cs
│   │   ├── PersistenceModels/
│   │   │   ├── StadiumPersistenceModel.cs
│   │   │   ├── StadiumExternalIdPersistenceModel.cs
│   │   │   └── OutboxMessagePersistenceModel.cs
│   │   ├── Configurations/
│   │   │   ├── StadiumConfiguration.cs
│   │   │   ├── StadiumExternalIdConfiguration.cs
│   │   │   └── OutboxMessageConfiguration.cs
│   │   ├── Mappers/
│   │   │   ├── StadiumMapper.cs
│   │   │   └── StadiumRehydrator.cs
│   │   └── Migrations/
│   ├── Repositories/
│   │   ├── StadiumRepository.cs
│   │   ├── SynchronizedRepository.cs
│   │   └── UnitOfWork.cs
│   ├── Queries/
│   │   └── Stadium/
│   │       ├── FindStadiumByExternalId/
│   │       └── WasStadiumActiveOn/
│   ├── Outbox/
│   │   ├── StadiumOutboxRouteRegistry.cs
│   │   ├── OutboxRoute.cs
│   │   ├── OutboxPoller.cs
│   │   ├── OutboxMessageDispatcher.cs
│   │   └── OutboxWriter.cs
│   ├── BackgroundServices/
│   │   ├── OutboxPollingPublisher.cs
│   │   └── OutboxPollingOptions.cs
│   └── DependencyInjection.cs
├── Presentation/
│   ├── GRPC/
│   │   └── Stadium/
│   │       ├── StadiumCommandGrpcService.cs
│   │       ├── StadiumQueryGrpcService.cs
│   │       ├── Translators/
│   │       │   ├── StadiumTranslator.cs
│   │       │   └── StadiumSummaryTranslator.cs
│   │       └── Validators/
│   │           ├── RegisterStadiumRequestValidator.cs
│   │           ├── UpdateStadiumAttributesRequestValidator.cs
│   │           ├── CloseStadiumRequestValidator.cs
│   │           └── ...
│   ├── Abstractions/
│   │   └── ITranslator.cs
│   ├── Extensions/
│   │   ├── ProtoConverters.cs
│   │   └── ErrorOrToRpcException.cs
│   ├── Interceptors/
│   │   └── ExceptionMappingInterceptor.cs
│   ├── DependencyInjection.cs
│   └── Program.cs
└── StadiumService.csproj
```

---

## Design Decisions

### No temporal period tracking for mutable attributes

`TeamService` uses `TeamIdentityPeriod` because historical correctness is the primary contract: "what was this team called on date X?" is a query the service must answer definitively. Stadium names, surfaces, and dimensions do not carry the same historical query burden in the current prediction model design. Park factors are typically computed over multi-year windows with the most recent physical configuration; backtesting over historical periods where the surface was different is a future concern.

When a stadium's physical attributes become an important historical query target (e.g., "what were the dimensions on the date of this 1993 game?"), the clean extension path is to introduce a `StadiumAttributesPeriod` child-entity collection — the same temporal pattern as `TeamIdentityPeriod`. The `StadiumAttributesUpdated` domain event already provides the raw material for reconstructing that history from the event stream if needed before the domain model is extended. Emit the old and new values in the payload deliberately for this reason.

### No alias ledger

`TeamService` and `PlayerService` need alias resolution because feeds present team/player names in free-form text that must be matched to a canonical ID. Stadium feeds use structured venue IDs (`MlbStatsApi` numeric ID, Retrosheet park code). There is no known stadium-ingestion feed that presents a stadium by free-form name and requires fuzzy resolution. Adding an alias ledger would add significant surface area (additional table, GIN index, fuzzy query handler, additional commands) for a use case that does not yet exist.

If a future ingestion source presents stadium names in free-form text (e.g., an unofficial historical dataset), add an alias ledger at that point. The extension is mechanical: copy the `TeamAlias` pattern with the alias collection on `Stadium`, a GIN-indexed `normalized_value` column, and a `ResolveStadiumByName` fuzzy query.

### Location and Dimensions as flat columns (not EF owned types)

EF Core owned type navigations have well-known quirks: optional owned navigations required changes in EF Core 7, behavior differs between table-splitting and separate-table configurations, and the generated migrations can be surprising. Since neither `Location` nor `FieldDimensions` is ever queried independently (no "give me all stadiums in Colorado" query exists in this spec), the additional complexity of owned navigations buys nothing. Flat columns with a hand-written mapper are simpler, faster to understand, and produce predictable migration SQL.

If LINQ queries over location attributes are added later (e.g., filter by country), EF column names are identical whether modeled as owned types or flat columns — the change would be in the EF configuration only, with no impact on the persistence model or migration data.

### `WasStadiumActiveOn` as a projection query (not a full aggregate load)

The Season Service calls `WasStadiumActiveOn` for every `ScheduleGame` command — it is the hottest read path in this service at Season Service write time. Loading the full aggregate (name, location, all attributes, external IDs) to answer a yes/no question about two date fields is wasteful. The dedicated projection query selects only `opened_on` and `closed_on`, and the index on `id` makes it a single-row PK lookup. This is one of only two queries in this service that belong in the Application layer rather than solely in the Presentation layer (the other being `FindStadiumByExternalId`, which is also consumed by ingestion pipelines outside the gRPC surface).

### `ClosedOn` semantics: half-open interval `[OpenedOn, ClosedOn)`

The active check is `openedOn <= date < closedOn`. A stadium opened on 1962-04-10 is active on that day (opened that day, first game that day). A stadium with `ClosedOn = 2019-09-26` is not active on 2019-09-26 — that is the first day the stadium is no longer operational. This matches the Season Service's intuition: a game cannot be scheduled on the stadium's closing day.

This convention is the same half-open interval used by `TeamIdentityPeriod` and `PlayerStatusPeriod`. Consistency across all temporal constructs in the repo matters for developer reasoning.

### `Elevation` stored as integer feet

Sub-foot precision is irrelevant for park-factor calculations. The run-environment effect of altitude scales with air density, which changes roughly 3.5% per 1,000 feet. At sea level, a 1-foot change in elevation changes air density by 0.0035% — immeasurable in game outcomes. Integer feet is sufficient for any prediction model using this data, and it matches the convention in public MLB park-factor literature (Coors Field is cited as "5,280 feet," not "5,280.2 feet").

---

## Open Questions

| Question | Status |
|---|---|
| `UpdateStadiumAttributes` proto: use `FieldMask`, wrapper types, or explicit `clear_*` booleans? | **Pending** — decide in the Contracts PR before implementing Presentation layer. Wrapper types (`google.protobuf.Int32Value`) are simplest for `capacity`; FieldMask is more general but adds proto complexity. |
| Historical surface/dimensions tracking: when does the prediction layer need it? | **Deferred** — tracked in root CLAUDE.md Phase 2 design. If Game Data Service backtesting reveals it is needed, extend domain with `StadiumAttributesPeriod` child entity. |
| Bulk registration command for historical backfill? | **Deferred** — add `RegisterStadiumsBatch` when Retrosheet ingestion is designed. |
| Should `ResolveStadiumByName` be added proactively for edge-case historical datasets? | **No** — add only if a concrete feed requires it. The extension path is clear (alias ledger + fuzzy query, copy Team Service pattern). |
| `RetractableRoof` game-day roof status: consumed by prediction models? | **Out of scope for this service** — roof status on a specific game date belongs to a future Game Environment service. Stadium Service only records the structural capability (`Type = RetractableRoof`). |

---

## Implementation Status

**Unbuilt.** The service currently contains only the default ASP.NET Core stub (`Program.cs`, `appsettings.json`). No packages referenced in `.csproj`.

**Build prerequisites:**

1. Add `Baseball.Contracts.Stadium.Api` and `Baseball.Contracts.Stadium.Events` packages to `Baseball.Contracts` repo and publish a new version.
2. Reference `Baseball.SharedKernel.Messaging` package in `StadiumService.csproj`.
3. Add `baseball_stadiums` database to `docker-compose.yml`.
4. Use `PlayerService` as the reference scaffold — copy the `.csproj` package references and the DI wiring, then adapt for this simpler aggregate structure (no temporal periods, no alias ledger, no `pg_trgm`).
