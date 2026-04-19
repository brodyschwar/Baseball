# CLAUDE.md — Stadium Service

The canonical source of truth for baseball stadium identity and physical characteristics. Owns the persistent facts about a ballpark — its location, structure, playing surface, dimensions, and operational lifecycle — that feed park-factor and environment-aware prediction models. Read-heavy reference service; the primary contract it fulfills for downstream services is "given a `StadiumId`, what are this park's physical attributes on a given date, and was it operational on a given date?"

Out of scope: game schedules (Season Service), weather data (future service), game-day operational state (ballpark open/closed on a specific game, future service), pricing, concessions.

---

## Architecture

**Clean Architecture + DDD + CQRS**, per the repo-wide conventions in the root `CLAUDE.md`. Dependency rule: Presentation → Application → Domain (zero framework refs). Infrastructure depends on Application abstractions only.

**Tech stack:** .NET 10, gRPC (`Grpc.AspNetCore`) + JSON transcoding (`Microsoft.AspNetCore.Grpc.JsonTranscoding`), PostgreSQL via EF Core 10 (Npgsql), `ErrorOr`, `FluentValidation`, Serilog. In-house CQRS dispatcher (no MediatR). Outbox → Kafka via `OutboxPollingPublisher`.

**Auth / tenancy:** No auth, no multi-tenancy. Interceptor chain is `ExceptionMappingInterceptor` only.

**Ports:**

| Endpoint | URL | Protocol |
|---|---|---|
| gRPC | `http://localhost:5400` | HTTP/2 |
| REST / JSON transcoding | `http://localhost:5401` | HTTP/1.1 |

See root CLAUDE.md → *Kestrel endpoint configuration* for the dual-endpoint rationale.

**Reference implementation:** Use `PlayerService` as the reference implementation for layer structure, persistence conventions, and outbox wiring. Use `TeamService` for the external-ID pattern. Unlike `TeamService`, StadiumService has no alias ledger. Unlike `PlayerService`, StadiumService tracks a child-entity collection (`StadiumAttributesPeriod`) for temporal attribute history.

---

## Domain Model

### The core design challenge: lifecycle vs. mutability

A stadium is a physical building at a fixed location. It opens, operates for decades, and eventually closes. Several of its attributes are **fixed at construction** and can never legitimately change: location, orientation, elevation, and opening date. Others can legitimately change over time: name (naming-rights deals), playing surface, capacity (after renovations), dimensions (after fence moves), and roof type (though rare in practice).

Prediction models building park factors need point-in-time accuracy: a model computing park factors for a 1990 game at Candlestick needs to know the 1990 surface, not the 2003 replacement. This drove the decision to model mutable physical attributes as a temporal child-entity collection (`StadiumAttributesPeriod`) rather than simple mutable fields — the same pattern as `TeamIdentityPeriod`.

**Immutable attributes** (set at registration, never changed by any command):
- `Location` (city, state/region, country)
- `OpenedOn` (opening date)
- `Orientation` (home plate compass direction — fixed at construction)
- `Elevation` (feet above sea level — a property of the site, not the building)

**Temporally tracked attributes** (each change opens a new `StadiumAttributesPeriod`):
- `PlayingSurface` — renovations replace natural grass with turf or vice versa
- `RoofType` — structural roof type
- `Capacity` — upper-deck closures, seat removals, renovations
- `Dimensions` — outfield fence moves

**Name** is mutable but not tracked temporally (changed by `UpdateStadiumAttributes`; raises `StadiumAttributesUpdated`).

**Lifecycle attributes** (changed by `CloseStadium`):
- `ClosedOn` — `null` means currently active

### Aggregate: `Stadium` (root)

```
Stadium (AggregateRoot<StadiumId>)
├── Name              (string)                             — mutable via UpdateStadiumAttributes
├── Location          (Location)                           — immutable after registration
├── OpenedOn          (DateOnly)                           — immutable after registration
├── ClosedOn          (DateOnly?)                          — null = still active; set by CloseStadium
├── Orientation       (StadiumOrientation)                 — immutable after registration
├── Elevation         (int)                                — feet above sea level; immutable after registration
├── AttributePeriods  (IReadOnlyList<StadiumAttributesPeriod>) — temporal history; exactly one open period
├── ExternalIds       (IReadOnlyList<StadiumExternalId>)   — external system identifiers
│
│   Convenience properties (delegate to CurrentAttributes):
├── CurrentAttributes (StadiumAttributesPeriod)            — currently-open period
├── PlayingSurface    (PlayingSurfaceType)
├── RoofType          (RoofType)
├── Capacity          (int?)
└── Dimensions        (FieldDimensions?)
```

**Factory methods:**
- `Stadium.Register(...)` — creates the aggregate and seeds all provided `StadiumAttributesPeriod` entries (first entry must have `EffectiveFrom == openedOn`; entries must be strictly ascending). Raises `StadiumRegistered` + `StadiumAttributesPeriodOpened` (one per period).
- `Stadium.Rehydrate(StadiumId, ..., IEnumerable<StadiumAttributesPeriod>, IEnumerable<StadiumExternalId>)` — reconstructs from persisted state with the full period collection. No events raised.
- `Stadium.Rehydrate(StadiumId, ..., RoofType, PlayingSurfaceType, int?, FieldDimensions?, ...)` — backward-compatible overload that constructs a single open period from flat attribute columns (used for pre-period data migration scenarios).

**Mutating methods:**
- `Rename(name)` — changes marketing name. Raises `StadiumAttributesUpdated`.
- `RecordAttributeChange(effectiveFrom, playingSurface, roofType, capacity, dimensions)` — closes the current open period (`EffectiveTo = effectiveFrom`) and opens a new one. Raises `StadiumAttributesPeriodOpened`.
- `Close(closedOn)` — permanently closes the stadium. Raises `StadiumClosed`.
- `AssignExternalId(externalId)` — idempotent on exact `(Source, Value)` match; conflict on same source with different value. Raises `StadiumExternalIdAssigned`.
- `RemoveExternalId(source)` — idempotent if source not assigned. Raises `StadiumExternalIdRemoved`.

**Query methods:**
- `GetAttributesOn(DateOnly date) → StadiumAttributesPeriod?` — returns the period active on the given date.
- `WasActiveOn(DateOnly date) → bool` — half-open interval: `OpenedOn <= date AND (ClosedOn IS NULL OR ClosedOn > date)`.

### Child entity: `StadiumAttributesPeriod`

```
StadiumAttributesPeriod (Entity<StadiumAttributesPeriodId>)
├── PlayingSurface  (PlayingSurfaceType)   — immutable within period
├── RoofType        (RoofType)             — immutable within period
├── Capacity        (int?)                 — immutable within period
├── Dimensions      (FieldDimensions?)     — immutable within period
├── EffectiveFrom   (DateOnly)             — inclusive start of period
└── EffectiveTo     (DateOnly?)            — exclusive end; null = currently open
```

Implements the Temporal Identity Period Pattern from the root CLAUDE.md. Exactly one period has `EffectiveTo == null` at all times (the currently-open period). Periods are ordered by `EffectiveFrom` and must be non-overlapping and contiguous.

**Methods:**
- `IsOpen` (bool property) — `EffectiveTo is null`.
- `Contains(DateOnly date) → bool` — `date >= EffectiveFrom && (EffectiveTo is null || date < EffectiveTo)`.
- `Close(DateOnly effectiveTo)` — aggregate-internal; called by `RecordAttributeChange` before opening the new period. Invariant: `effectiveTo >= EffectiveFrom`.
- `SetEffectiveTo(DateOnly? newTo)` — internal; for historical data revision during backfill. Can re-open a period by setting to null. Invariant: if non-null, `newTo >= EffectiveFrom`.

**Period invariants enforced on `Stadium`:**
- At least one period must always exist.
- Exactly one period with `EffectiveTo == null` must exist.
- `RecordAttributeChange` rejects `effectiveFrom <= currentOpen.EffectiveFrom` (must advance time).
- `effectiveFrom` must be `>= OpenedOn` and (if stadium is closed) `< ClosedOn`.

### Value object: `Location`

```
Location (ValueObject)
├── City     (string, required)           — "Denver", "San Francisco"
├── State    (string?, optional)          — "CO", "CA"; null for international parks (NPB, KBO)
└── Country  (string, required)           — "USA", "Japan", "South Korea"
```

`Country` is required because this service tracks stadiums across multiple leagues including NPB and KBO. `State` is optional to accommodate international venues where a state/province equivalent may not apply.

Location is stored as three flat columns on the `stadiums` table — not a separate table or EF owned type navigation. This avoids the complexity of EF owned-type nullable handling and keeps the mapper straightforward.

### Value object: `FieldDimensions`

```
FieldDimensions (ValueObject)
├── LeftField    (int, required)   — feet from home plate to left field foul pole
├── LeftCenter   (int?, optional)  — feet; null if not recorded
├── Center       (int, required)   — feet to deepest center field point
├── RightCenter  (int?, optional)  — feet; null if not recorded
└── RightField   (int, required)   — feet from home plate to right field foul pole
```

`FieldDimensions` is nullable on `StadiumAttributesPeriod`. Within a non-null instance, `LeftField`, `Center`, and `RightField` are always required; `LeftCenter` and `RightCenter` are optional (many parks have no intermediate power-alley markers in historical records).

**Persistence:** Five nullable `INT` columns on the `stadium_attribute_periods` table. All five being `NULL` means no dimensions recorded. If any of `left_field`, `center`, `right_field` is non-null while another required column is null, rehydration fails with a `DomainException` (data integrity error, not a valid state).

**Validation:** All non-null dimension values must be positive integers. The service does not enforce physical plausibility bounds — those are soft constraints that would reject valid edge cases in historical data.

### Value object: `StadiumExternalId`

```
StadiumExternalId (ValueObject)
├── Source  (StadiumExternalIdSource enum)
└── Value   (string, max 64 chars)
```

**`StadiumExternalIdSource` enum:** `MlbStatsApi` (numeric venue ID, e.g., "31" for Fenway), `Retrosheet` (park code, e.g., "BOS07").

Uniqueness: `(Source, Value)` is globally unique across all stadiums. Enforced by unique index + Application-layer conflict check on assignment.

### Value object: `StadiumId`

`record struct StadiumId(Guid Value)`. Minted via `StadiumId.New()`; rehydrated via `StadiumId.FromGuid(Guid)`.

### Value object: `StadiumAttributesPeriodId`

`record struct StadiumAttributesPeriodId(Guid Value)`. Minted via `StadiumAttributesPeriodId.New()`; rehydrated via `StadiumAttributesPeriodId.From(Guid)`. App-generated (never DB-generated); requires `ValueGeneratedNever()` in EF configuration.

---

## Enums

### `RoofType` (domain) / `StadiumType` (proto)

The domain enum is named `RoofType`; the proto enum is named `StadiumType`. Both map to the same integer values.

```
RoofType / StadiumType
├── OpenAir           — no roof; fully exposed to weather
├── FixedRoof         — permanent enclosed roof; climate-controlled interior
└── RetractableRoof   — roof opens and closes; may play in either condition on a given date
```

Primary input for weather-sensitive prediction features. An `OpenAir` park in April in Chicago is a fundamentally different run environment from a climate-controlled `FixedRoof` dome. `RetractableRoof` game-day roof status is out of scope for this service.

### `StadiumOrientation`

```
StadiumOrientation
├── N, NE, E, SE, S, SW, W, NW  — home plate compass direction (8 cardinal/intercardinal points)
```

Captures the direction a batter faces when standing at home plate. Relevant for sun/shadow modeling and wind direction relative to park orientation. Eight points is sufficient granularity for prediction models.

### `PlayingSurfaceType`

```
PlayingSurfaceType
├── NaturalGrass   — natural turf; slower ground balls, more field variation
├── ArtificialTurf — synthetic carpet; faster ground balls, truer bounces
└── Hybrid         — natural grass reinforced with synthetic fibers (e.g., Desso GrassMaster)
```

`Hybrid` systems are increasingly common in modern MLB ballparks and warrant a distinct category because their properties are measurably different from pure natural grass.

---

## Identity Resolution

Stadium identity resolution is **deterministic only** — no fuzzy name search. Stadium feeds use structured venue IDs from their source system.

`GetStadiumByExternalId(source, value)` → `StadiumId` is the single resolution path. Deterministic lookup via `StadiumExternalIdSource` + value key against the `stadium_external_ids` table.

**No alias ledger.** Stadium names (Candlestick Park, 3Com Park, Monster Park) are handled at the ingestion layer by maintaining `StadiumExternalId` entries. The `Name` field holds the current marketing/operational name; historical names are not tracked in the domain model.

---

## Commands

| Command | Notes |
|---|---|
| `RegisterStadium` | `name`, `location`, `openedOn`, `orientation`, `elevation`, `attributePeriods` (list), `initialExternalIds?`. Seeds all provided `StadiumAttributesPeriod` entries; first entry's `effectiveFrom` must equal `openedOn`; entries must be strictly ascending. Raises `StadiumRegistered` + `StadiumAttributesPeriodOpened` (once per seeded period). |
| `UpdateStadiumAttributes` | `(stadiumId, name?)`. Name-only mutation. At least one field must be provided. Raises `StadiumAttributesUpdated`. |
| `RecordStadiumAttributeChange` | `(stadiumId, effectiveFrom, playingSurface, roofType, capacity?, dimensions?)`. Closes current open period; opens new period from `effectiveFrom`. Invariants: `effectiveFrom > currentOpen.EffectiveFrom`; `effectiveFrom >= openedOn`; if closed, `effectiveFrom < closedOn`. Raises `StadiumAttributesPeriodOpened`. |
| `CloseStadium` | `(stadiumId, closedOn)`. Invariants: `closedOn > openedOn`; must not already be closed. Raises `StadiumClosed`. |
| `AssignStadiumExternalId` | `(stadiumId, source, value)`. Conflict if `(source, value)` already exists on any other stadium. Idempotent on exact `(source, value)` match on this stadium. Raises `StadiumExternalIdAssigned`. |
| `RemoveStadiumExternalId` | `(stadiumId, source)`. Idempotent if source not assigned. Raises `StadiumExternalIdRemoved`. |

**`RegisterStadium` invariants:** `name` non-empty, max 200 chars; `location.city` and `location.country` non-empty; `elevation` in `[-1400, 15000]`; `attributePeriods` must be non-empty; first entry's `effectiveFrom` must equal `openedOn`; entries must be strictly ascending by `effectiveFrom`; within each period: `capacity` (if provided) positive; `dimensions` (if provided): `leftField`, `center`, `rightField` positive, `leftCenter`/`rightCenter` positive when provided; `initialExternalIds` no duplicate `Source` values.

**`UpdateStadiumAttributes` invariants:** At least one field must be provided. `name`, if provided, must be non-empty, max 200 chars. Cannot change immutable fields (`Location`, `OpenedOn`, `Orientation`, `Elevation`).

---

## Queries

| Query | Notes |
|---|---|
| `GetStadiumById(StadiumId)` | Full stadium snapshot including all `ExternalIds`. |
| `GetStadiumsByIds(IEnumerable<StadiumId>)` | Batch hydration. Single query with `WHERE id = ANY(@ids)`. |
| `GetStadiumByExternalId(source, value)` | Returns `StadiumId?` (null if not found) — used by ingestion pipelines. |
| `WasStadiumActiveOn(StadiumId, DateOnly)` | Returns `bool`. Active if `openedOn <= date AND (closedOn IS NULL OR closedOn > date)`. **Projection query** — never loads the full aggregate. Hot read path for Season Service. |
| `GetAllStadiums(includeClosedStadiums?)` | Returns summary list (no ExternalIds, no periods). Defaults to active-only. |
| `GetStadiumAttributesOn(StadiumId, DateOnly)` | Returns the stadium's physical attributes (`name`, `location`, `type`, `orientation`, `surface`, `elevation`, `capacity`, `dimensions`) by finding the `StadiumAttributesPeriod` active on the given date. Returns `Error.NotFound` if the stadium did not exist, was not active, or has no period active on that date. |
| `GetStadiumAttributePeriods(StadiumId)` | Returns all attribute periods ordered by `EffectiveFrom`. Used for backfill and historical audits. |

**`WasStadiumActiveOn` implementation note:** Projection query selects only `opened_on` and `closed_on`. Active check: `model.OpenedOn <= date && (model.ClosedOn == null || model.ClosedOn > date)`. Half-open interval: `ClosedOn` is the first day the stadium is no longer active.

**`GetStadiumAttributesOn` implementation note:** Two-stage query: (1) check that stadium exists and was active on the date; (2) find the attribute period where `EffectiveFrom <= date AND (EffectiveTo IS NULL OR EffectiveTo > date)`.

---

## Domain Events (topic `ref.baseball.stadiums`)

**Partition key:** `StadiumId`.

| Event | Discriminator |
|---|---|
| `StadiumRegistered` | `stadium.registered` |
| `StadiumAttributesUpdated` | `stadium.attributes-updated` |
| `StadiumAttributesPeriodOpened` | `stadium.attributes-period-opened` |
| `StadiumClosed` | `stadium.closed` |
| `StadiumExternalIdAssigned` | `stadium.external-id-assigned` |
| `StadiumExternalIdRemoved` | `stadium.external-id-removed` |

**`StadiumRegistered` payload:** full snapshot including initial `ExternalIds`. Also fires `StadiumAttributesPeriodOpened` for the initial period.

**`StadiumAttributesUpdated` payload:** `(stadiumId, oldName, newName, oldPlayingSurface, newPlayingSurface, oldCapacity, newCapacity, oldDimensions, newDimensions)`. Includes old and new values for all mutable fields so consumers can cheaply determine relevance. Note: raised only by `Rename()` — physical attribute changes now raise `StadiumAttributesPeriodOpened` instead.

**`StadiumAttributesPeriodOpened` payload:** `(stadiumId, periodId, effectiveFrom, previousPeriodClosedAt?, playingSurface, roofType, capacity?, dimensions?)`. Complete snapshot of the new period. `previousPeriodClosedAt` is null for the initial period seeded at registration.

**`StadiumClosed` payload:** `(stadiumId, closedOn, openedOn)`. Including `openedOn` lets consumers compute operational lifespan without a second lookup.

**`StadiumExternalIdAssigned` payload:** `(stadiumId, source, value)`.

**`StadiumExternalIdRemoved` payload:** `(stadiumId, source, removedValue)`. Including `removedValue` lets consumers invalidate caches keyed by that external ID.

---

## Domain Errors

```
StadiumDomainErrors
├── NameCannotBeEmpty                           — name validation
├── NameTooLong                                 — name > 200 chars
├── ElevationOutOfRange                         — elevation not in [-1400, 15000]
├── CapacityMustBePositive                      — capacity <= 0
├── InvalidDimensions                           — required dimension field <= 0
├── ClosingDateNotAfterOpeningDate              — closedOn must be strictly after openedOn
├── AlreadyClosed                               — CloseStadium on already-closed stadium
├── ExternalIdSourceAlreadyAssigned(source)     — source already has a value on this stadium
├── ExternalIdSourceNotFound(source)            — RemoveStadiumExternalId on unassigned source
├── AttributePeriodEffectiveDateTooEarly        — effectiveFrom <= current open period's EffectiveFrom
├── AttributePeriodEffectiveDateBeforeOpen      — effectiveFrom < OpenedOn
└── AttributePeriodEffectiveDateAfterClose      — effectiveFrom >= ClosedOn
```

Invariant violations throw `DomainException`. Expected failures (not found, conflict, validation) flow through `ErrorOr` and never throw.

---

## Persistence Notes

### Tables

```
stadiums                    — aggregate root + immutable fields; one row per stadium
stadium_external_ids        — (stadium_id, source) compound PK; global (source, value) unique index
stadium_attribute_periods   — one row per StadiumAttributesPeriod; FK to stadiums.id; cascade delete
outbox_messages             — outbox pattern; (id) PK; partial index on processed_at IS NULL
```

**`Location` is stored as three flat columns on `stadiums`**, not a separate table or EF owned type. Rationale: no independent querying; avoids owned-type nullable complexity; mapper decomposition is straightforward.

**Physical attributes** (`PlayingSurface`, `RoofType`, `Capacity`, `FieldDimensions`) are stored on `stadium_attribute_periods`, not on `stadiums`. The `stadiums` table retains only the immutable fields.

### Persistence Models

```
StadiumPersistenceModel
├── Id                  Guid
├── Name                string
├── LocationCity        string
├── LocationState       string?
├── LocationCountry     string
├── OpenedOn            DateOnly
├── ClosedOn            DateOnly?
├── Orientation         int              (StadiumOrientation enum value)
├── Elevation           int
├── ExternalIds         List<StadiumExternalIdPersistenceModel>   (navigation)
└── AttributePeriods    List<StadiumAttributesPeriodPersistenceModel>  (navigation)

StadiumAttributesPeriodPersistenceModel
├── Id                  Guid             (app-generated; ValueGeneratedNever)
├── StadiumId           Guid             (FK to stadiums.id)
├── PlayingSurface      int              (PlayingSurfaceType enum value)
├── RoofType            int              (RoofType enum value)
├── Capacity            int?
├── DimensionsLeftField     int?
├── DimensionsLeftCenter    int?
├── DimensionsCenter        int?
├── DimensionsRightCenter   int?
├── DimensionsRightField    int?
├── EffectiveFrom       DateOnly
└── EffectiveTo         DateOnly?

StadiumExternalIdPersistenceModel
├── StadiumId   Guid        (FK to stadiums.id; part of compound PK)
├── Source      int         (StadiumExternalIdSource enum value; part of compound PK)
└── Value       string      (max 64)
```

### EF Core Configuration

`StadiumConfiguration`:
- `ToTable("stadiums")`
- `HasMany(s => s.ExternalIds).WithOne().HasForeignKey(e => e.StadiumId).OnDelete(Cascade)`
- `HasMany(s => s.AttributePeriods).WithOne().HasForeignKey(p => p.StadiumId).OnDelete(Cascade)`
- Partial index `WHERE closed_on IS NULL` (name: `ix_stadiums_active`) — active-stadium queries
- Index on `opened_on` (name: `ix_stadiums_opened_on`) — defensive for future date-range queries

`StadiumExternalIdConfiguration`:
- `ToTable("stadium_external_ids")`
- `HasKey(e => new { e.StadiumId, e.Source })`
- `HasIndex(e => new { e.Source, e.Value }).IsUnique()` (name: `ux_stadium_external_ids_source_value`) — global cross-stadium uniqueness

`StadiumAttributesPeriodConfiguration`:
- `ToTable("stadium_attribute_periods")`
- `HasKey(p => p.Id)` with `ValueGeneratedNever()` — app-generated GUID
- `HasIndex(p => new { p.StadiumId, p.EffectiveFrom }).IsUnique()` (name: `ix_stadium_attribute_periods_stadium_effective_from`) — no two periods start on the same date for the same stadium

### Indexes

| Table | Index | Purpose |
|---|---|---|
| `stadiums` | `(id)` PK | Primary lookup |
| `stadiums` | Partial `WHERE closed_on IS NULL` | Active-stadium filter in `GetAllStadiums` |
| `stadiums` | `(opened_on)` | Defensive for future date-range queries |
| `stadium_external_ids` | `(stadium_id, source)` PK | Compound PK |
| `stadium_external_ids` | `(source, value)` UNIQUE | Cross-aggregate uniqueness; primary lookup for `GetStadiumByExternalId` |
| `stadium_attribute_periods` | `(id)` PK | Primary lookup |
| `stadium_attribute_periods` | `(stadium_id, effective_from)` UNIQUE | Period uniqueness; lookup for `GetStadiumAttributesOn` |
| `outbox_messages` | `(id)` PK | — |
| `outbox_messages` | Partial `WHERE processed_at IS NULL` | Outbox polling scan |

No `pg_trgm` extension or GIN index — StadiumService has no fuzzy name resolution.

### Mapper (`StadiumMapper`)

`Domain → Persistence` on save. Flat fields are a direct copy. `Location` decomposes to three columns. Enum fields store as `int`.

External IDs use reconciliation: remove entries whose `Source` is no longer in the domain collection, add entries whose `Source` is new.

Attribute periods use reconciliation: remove period models not in the aggregate (via `Remove()` for proper EF tracking of app-generated PKs — see root CLAUDE.md EF Core child collection tracking pattern); update `EffectiveTo` on survivors; append new periods.

### Rehydrator (`StadiumRehydrator`)

`Persistence → Domain` via `Stadium.Rehydrate(...)`. Reconstructs `Location` from three flat columns. Reconstructs each `StadiumAttributesPeriod` ordered by `EffectiveFrom`, calling `BuildDimensions()` per period. `BuildDimensions()` requires all three non-nullable dimension columns (`LeftField`, `Center`, `RightField`) to be either all non-null or all null — partial null is a `DomainException`. Reconstructs `StadiumExternalId` collection.

### DbContext

`StadiumDbContext` implements `IStadiumDbContext` (write: `DbSet<T>` + `SaveChangesAsync`) and `IStadiumDbQueryContext` (read: `IQueryable<T>` with `AsNoTracking`). DbSets: `Stadiums`, `StadiumExternalIds`, `AttributePeriods`, `OutboxMessages`.

`OnModelCreating` does **not** call `HasPostgresExtension("pg_trgm")` — no fuzzy search in this service.

**Database name:** `baseball_stadiums`.

---

## Design Notes

### Temporal attribute periods vs. simple mutable fields

The initial CLAUDE.md design proposed simple mutable fields for attributes like `PlayingSurface` and `Dimensions`, deferring temporal tracking. The implementation adopted the temporal period pattern (`StadiumAttributesPeriod`) because point-in-time historical queries ("what were this park's attributes in 1990?") are a first-class requirement for backtesting prediction models. Surface type, capacity, and dimensions changes all materially affect run environment and cannot be collapsed to "current state only."

The `StadiumAttributesUpdated` event is retained (raised by `Rename()`) for backward compatibility with existing downstream subscribers. New physical attribute changes raise `StadiumAttributesPeriodOpened` instead.

### No alias ledger

`TeamService` and `PlayerService` need alias resolution because feeds present names in free-form text. Stadium feeds use structured venue IDs (`MlbStatsApi` numeric ID, Retrosheet park code). There is no known stadium-ingestion feed that presents a stadium by free-form name requiring fuzzy resolution. If a future source requires it, add an alias ledger at that point (copy the `TeamAlias` pattern with GIN-indexed `normalized_value` column).

### Location and Dimensions as flat columns (not EF owned types)

EF Core owned type navigations have well-known quirks around optional navigation nullability that differ across versions. Since neither `Location` nor `FieldDimensions` is ever queried independently, the complexity of owned navigations buys nothing. Flat columns with a hand-written mapper are simpler and produce predictable migration SQL.

### `WasStadiumActiveOn` as a projection query

The Season Service calls `WasStadiumActiveOn` for every `ScheduleGame` command — the hottest read path at Season Service write time. Loading the full aggregate to answer a yes/no question about two date fields is wasteful. The dedicated projection query selects only `opened_on` and `closed_on`.

### `ClosedOn` semantics: half-open interval `[OpenedOn, ClosedOn)`

Active check: `openedOn <= date < closedOn`. A stadium with `ClosedOn = 2019-09-26` is not active on 2019-09-26 — that is the first day the stadium is no longer operational. Consistent with `TeamIdentityPeriod` and `PlayerStatusPeriod` half-open interval semantics across the repo.

### `Elevation` stored as integer feet

Sub-foot precision is irrelevant for park-factor calculations. The run-environment effect of altitude scales with air density, which changes ~3.5% per 1,000 feet. Integer feet matches the convention in public MLB park-factor literature.

### `RoofType` (domain) vs. `StadiumType` (proto)

The domain enum is named `RoofType` to clarify that it describes the structural roof configuration, not the stadium type in a general sense. The proto enum retains `StadiumType` for backward compatibility with the original contracts design. Presentation-layer converters map between them.

### App-generated GUIDs for `StadiumAttributesPeriodId`

`StadiumAttributesPeriodId` values are minted in the domain (`.New()`) before the aggregate is persisted. EF Core must be configured with `ValueGeneratedNever()` on the period `Id` column — without this, EF treats the column as an identity column and the INSERT will fail or produce duplicate-key errors. This is the same pattern documented in the root CLAUDE.md for child entity collections.
