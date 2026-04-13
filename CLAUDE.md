# Baseball Predictions — Reference Services Plan

## Context

We are decomposing a previously monolithic `BaseballReferenceDataServer` into a set of focused reference-data microservices. Reference data is the slowly-changing, authoritative "what exists in baseball" data that downstream prediction, odds, and betting services will rely on. This document focuses on the **business / domain** responsibilities of each service — not how they are wired together, deployed, or persisted.

The legacy domain contains the following aggregates: `League` (with `Conference` and `Division` child entities), `Team`, `Player`, `Stadium`, `Season` (with `TeamSeason` child entity and `ScheduledGame` entities), plus supporting enums (`GameType`, `StadiumType`, `StadiumOrientation`, `PlayingSurfaceType`).

## Guiding domain questions

Reference services collectively must answer questions like:

- What leagues, conferences, and divisions exist, and how are they structured today vs. historically?
- Which teams play in which league/division, and how has that alignment changed season-over-season?
- Who are the players, what are their identifying details (DOB, MLB ID, aliases), and how do we resolve a name from a data feed to a canonical player?
- Where are games played? What are the physical characteristics of a stadium that influence play (dimensions, elevation, surface, orientation, roof)?
- For a given season, what is the schedule? Who plays whom, where, when, and what type of game (regular, postseason, spring training, etc.)?
- For a given team in a given season, what is their division/conference alignment and full slate of scheduled games?

## Proposed services

### 1. League Service
**Owns:** `League`, `Conference`, `Division`.

**Domain questions it answers:**
- What leagues do we track (MLB, MiLB affiliates, NPB, KBO, etc.)?
- What is the conference/division structure within a league?
- Does a given conference or division exist in a given league?
- Which conference does a division belong to?

**Key business rules:**
- A division must belong to a conference that exists within the same league.
- League structure is versioned/historical — divisions can be added, renamed, or realigned over time, and downstream services need to know which structure was in effect for a given date or season.

---

### 2. Team Service
**Owns:** `Team` (canonical team identity: name, code, history).

**Domain questions it answers:**
- What teams exist and what is their canonical name and short code?
- How do we resolve an external feed's team identifier (abbreviation, full name, alternate name) to our canonical `TeamId`?
- What is a team's historical identity (relocations, rebrands)?

**Key business rules:**
- A team's league/division membership is **not** owned here — that is a season-scoped fact handled by the Season Service. Team Service only owns the team's enduring identity.

---

### 3. Player Service
**Owns:** `Player` (name, aliases, MLB ID, date of birth).

**Domain questions it answers:**
- Who is this player? Given a name from a feed, which canonical `PlayerId` does it map to?
- What aliases / alternate spellings does a player go by?
- What is the player's date of birth (used for age-based features in prediction models)?
- Is there an MLB-assigned ID we can cross-reference?

**Key business rules:**
- Aliases are first-class — name disambiguation is a primary use case for downstream prediction services consuming many heterogeneous data feeds.
- Player identity is independent of team affiliation; roster/team-membership history is a separate concern (likely owned by a future Roster service, not in scope here).

---

### 4. Stadium Service
**Owns:** `Stadium` (name, location, opening/closing date, type, orientation, surface, dimensions, elevation, capacity).

**Domain questions it answers:**
- Where is this stadium and what are its physical characteristics that affect play?
- Is it a dome, retractable, or open-air? What is the field orientation (relevant for sun/shadow effects)? What is the playing surface (grass vs. turf)?
- What are the outfield dimensions and elevation (relevant for park-factor calculations in prediction models)?
- Was this stadium operational on a given date?

**Key business rules:**
- Stadiums have lifecycles (opening/closing dates). Queries for "stadium for a game on date X" must respect that the stadium was active.
- Physical attributes are the primary value here — this service exists largely to feed park-factor and environment-aware prediction features.

---

### 5. Season Service
**Owns:** `Season`, `TeamSeason`, `ScheduledGame`.

**Domain questions it answers:**
- For a given year/season, which teams are participating and in which division/conference are they aligned?
- What is the full schedule of games for a season?
- For a given team in a given season, what is their full slate of scheduled games?
- What type of game is each scheduled game (regular season, postseason, spring training, etc.)?
- What is the most recent season we have data for?
- Where and when is a specific game scheduled to be played?

**Key business rules:**
- A season is the unit that binds together teams, their league alignment, stadiums, and the schedule for one year of play.
- A `ScheduledGame` requires two distinct teams, a stadium, a date/time, and a `GameType`.
- A team's division/conference assignment is **per-season** — realignments happen and historical correctness matters for backtesting prediction models.
- Both home and away teams must be participants in the season before a game involving them can be scheduled.
- This service depends on the existence of leagues, teams, and stadiums but does not own them — it composes them into the season-level view.

---

## Architecture Patterns

All services in this repository follow the same Clean Architecture + DDD + CQRS conventions, lifted from the `FinancialReferences` repository. New services should be scaffolded against these patterns rather than reinventing them.

**Stack:** .NET 10 / C#, PostgreSQL via Npgsql EF Core 10, gRPC (`Grpc.AspNetCore`), Serilog, FluentValidation, ErrorOr.

**Shared contracts (separate repository):** gRPC `.proto` files and event/message contracts do **not** live in this repo. They are owned by a dedicated contracts repository and published as **GitHub Packages** (NuGet for the generated C# clients/messages, and the raw protos for any non-.NET consumers). Services in this repo consume them as versioned package references. This keeps schema versioning independent of service deployments and enforces a single source of truth for cross-service contracts. When a service needs to evolve a contract, the change is made in the contracts repo, a new package version is published, and consuming services bump their reference.

### Project layout (per service)

Each service is its own project in the solution and is split into four layers, each with its own folder and `DependencyInjection.cs`:

```
<ServiceName>/
├── Domain/             # Pure domain — no framework dependencies
│   ├── Models/         # AggregateRoot, Entity, ValueObject base classes
│   ├── <Aggregate>/    # Aggregate roots, child entities, domain events
│   ├── ValueObjects/   # Strongly-typed IDs and value objects
│   ├── Enums/
│   └── Events/         # IDomainEvent implementations
├── Application/        # Use case orchestration — depends on Domain only
│   ├── Abstractions/
│   │   ├── Messaging/  # ICommand, IQuery, ICommandHandler, IQueryHandler
│   │   ├── Repositories/  # IRepository<TAggregate>, IUnitOfWork
│   │   └── Contexts/   # IApplicationDbContext, IOutboxDbContext
│   ├── <Aggregate>/<UseCase>/  # One folder per command/query
│   │   ├── <UseCase>Command.cs
│   │   ├── <UseCase>CommandHandler.cs
│   │   └── <UseCase>Validator.cs
│   └── DependencyInjection.cs
├── Infrastructure/     # EF Core, persistence, outbox, external integrations
│   ├── Persistence/
│   │   ├── <Aggregate>/   # *PersistenceModel (EF model), *Mapper, *Rehydrator, *Repository
│   │   └── ApplicationDbContext.cs
│   ├── Outbox/         # OutboxMessage, OutboxPollingPublisher
│   └── DependencyInjection.cs
└── Presentation/ (or root)      # gRPC services, interceptors, Program.cs
    ├── Services/       # gRPC service implementations
    └── Interceptors/
```

The Domain layer has **zero** framework references. Application depends only on Domain. Infrastructure depends on Application + Domain. Presentation depends on all three for composition.

### Domain layer

- **`Entity<TId>`** and **`AggregateRoot<TId>`** base classes. Aggregate roots additionally hold a `_domainEvents` list and expose `Raise(IDomainEvent)`, a read-only `DomainEvents` property, and `ClearDomainEvents()`. Repositories read `DomainEvents` then call `ClearDomainEvents()` after writing events to the outbox.
- **Strongly-typed IDs as value objects** (e.g. `PlayerId`, `TeamId`). New IDs are minted via `<Id>.New()`; rehydrated from persistence via `<Id>.From(Guid)`. Composite IDs (e.g. `TeamSeasonId(TeamId, SeasonId)`, `SeasonId(LeagueId, Year)`) are also value objects with structural equality.
- **`ValueObject`** base class implements structural equality by component list.
- **Builder pattern** for constructing aggregates: nested `Builder` class with fluent setters and a private constructor on the aggregate, so the aggregate can only be constructed through the builder. Used both for *new* entity creation (`Builder.New().AsNewEntity()...Build()`) and for *rehydration* from persistence (`Builder.New().SetId(existingId)...Build()`).
- **Invariants enforced in the constructor / mutating methods**, never by the caller. Invalid state throws `DomainException`.
- **Domain events** are POCOs implementing `IDomainEvent`, raised inside aggregate methods (`Raise(new PlayerCreated(ID))`). They are pulled by the repository at save time, never dispatched directly.
- **`OutboxEventTypeAttribute`** on each domain event provides a stable string discriminator for serialization to the outbox — decoupled from the .NET type name so events can be renamed without breaking consumers.

### Application layer (CQRS, no MediatR)

- **In-house dispatchers.** `ICommand<TResponse>` / `IQuery<TResponse>` are marker interfaces; `ICommandHandler<TCommand, TResponse>` / `IQueryHandler<TQuery, TResponse>` are the handler contracts. A custom dispatcher resolves the handler from DI by closed generic type and invokes it. No MediatR.
- **One folder per use case** under `Application/<Aggregate>/<UseCase>/`, containing the command/query, its handler, and its FluentValidation validator. This keeps each use case self-contained and easy to find.
- **`ErrorOr<T>` return types** on every handler. Handlers never throw for expected failures (not found, validation, conflict, business rule violation) — they return `Error.NotFound(...)`, `Error.Validation(...)`, `Error.Conflict(...)`, etc. Exceptions are reserved for true bugs.
- **FluentValidation** validators are registered per command/query and run by the dispatcher pipeline before the handler executes; validation failures are converted to `ErrorOr` validation errors.
- **`IRepository<TAggregate, TId>`** abstractions live in Application; concrete EF implementations live in Infrastructure. Repositories expose aggregate-shaped operations (`GetById`, `Add`, `Update`), not generic `IQueryable`. The `TId` parameter is the aggregate's strongly-typed id value object so repository signatures stay type-safe across aggregates.
- **`IUnitOfWork`** coordinates atomic commits. Handlers call `repo.Add(aggregate)` then `unitOfWork.SaveChangesAsync(ct)`. SaveChanges atomically persists aggregate mutations **and** outbox messages in a single DB transaction.
- **`IApplicationDbContext` / `IOutboxDbContext`** abstractions in Application keep handlers free of EF Core types. Infrastructure provides the concrete `DbContext` implementing both.
- **Identity resolution queries** (e.g. `GetPlayerByMlbId`, `GetTeamByCode`) are first-class queries alongside the canonical `GetPlayerById` — see Identity resolution below.

### Infrastructure layer

- **Persistence models are separate from domain entities.** EF maps `*PersistenceModel` classes (e.g. `PlayerPersistenceModel`) which are flat persistence DTOs. Hand-written **`*Mapper`** classes convert domain → persistence model on save, and **`*Rehydrator`** classes (implementing `IRehydrator<TPersistenceModel, TAggregate>`) reconstruct the domain aggregate from its persistence representation using the aggregate's `Builder`. This keeps EF concerns out of the domain entirely.
- **Repositories** are implemented per aggregate. They use the mapper on save and the rehydrator on load. They also pull domain events from the aggregate and write them to the outbox in the same `DbContext` transaction.
- **`IPersistenceSynchronizer`** pattern: each repository registers itself with the unit of work as a synchronizer. On `SaveChangesAsync`, the unit of work asks each synchronizer to flush its tracked aggregate state into the `DbContext` before calling `SaveChangesAsync` on EF.
- **Outbox pattern:**
  - `OutboxMessage` table holds `(Id, EventType, Payload, OccurredAt, ProcessedAt?)`. Domain events are serialized into outbox rows in the same transaction as the aggregate mutation — no dual-write problem.
  - `OutboxPollingPublisher` is a `BackgroundService` that polls unprocessed outbox rows and dispatches them to Kafka topics, marking them processed on success. Permanent failures go to a DLQ topic.
  - Topic naming convention: `ref.<service>.<aggregate>` (e.g. `ref.baseball.players`, `ref.baseball.scheduled-games`). Messages are keyed by the aggregate ID for partition affinity.

### Presentation / gRPC layer

- **gRPC services** are thin: they translate proto requests into commands/queries, dispatch via the in-house dispatcher, and translate `ErrorOr<T>` results back into proto responses or `RpcException`s.
- **Interceptor pipeline:** `AuthInterceptor` → (optional `TenantInterceptor`) → `ExceptionMappingInterceptor`. The exception mapper converts `ErrorOr` errors into the appropriate gRPC `StatusCode` (`NotFound` → `NOT_FOUND`, `Validation` → `INVALID_ARGUMENT`, `Conflict` → `ALREADY_EXISTS`, `Unauthorized` → `PERMISSION_DENIED`, etc.).
- This repository is **single-tenant** (these are global baseball reference facts, not multi-tenant SaaS data) — so unlike `FinancialReferences`, no `TenantInterceptor` and no RLS. Auth is still required for write commands; reads may be open or `Authenticated` depending on the service.
- **JSON transcoding** is enabled via `Microsoft.AspNetCore.Grpc.JsonTranscoding` (`AddGrpcJsonTranscoding()` in the Presentation DI) and HTTP annotations on every RPC in the proto. This allows REST clients to call any RPC with standard HTTP verbs and JSON bodies.

### Kestrel endpoint configuration (dual-port)

Every gRPC service in this repo listens on **two separate ports** — one HTTP/2-only for gRPC and one HTTP/1.1-only for JSON transcoding. A single port cannot serve both protocols without TLS (Kestrel's HTTP/2 without TLS requires the connection to be HTTP/2 from the start, which breaks HTTP/1.1 REST clients).

`appsettings.json` pattern — copy for every new service, substituting the correct port numbers:

```json
"Kestrel": {
  "Endpoints": {
    "Grpc": {
      "Url": "http://localhost:XXXX",
      "Protocols": "Http2"
    },
    "Rest": {
      "Url": "http://localhost:YYYY",
      "Protocols": "Http1"
    }
  }
}
```

**Do not use `EndpointDefaults: Http2`** — that forces the single listener to HTTP/2 only and breaks transcoding.

**Cross-service gRPC clients must point at the gRPC port**, not the REST port. Configure this in `appsettings.json` under `ServiceEndpoints` in the consuming service.

**Port assignments:**

| Service | gRPC (HTTP/2) | REST / Transcoding (HTTP/1) |
|---|---|---|
| LeagueService | 5100 | 5101 |
| PlayerService | 5200 | 5201 |
| TeamService | 5300 | 5301 |
| StadiumService | 5400 | 5401 |
| SeasonService | 5500 | 5501 |

### Dependency injection

- Each layer exposes a single `DependencyInjection.cs` static class with an `Add<Layer>(this IServiceCollection)` extension method. The service's `Program.cs` calls `AddDomain()`, `AddApplication()`, `AddInfrastructure(config)`, and `AddPresentation()` in order.
- Handlers, validators, repositories, mappers, and rehydrators are all registered by assembly scan in their respective `DependencyInjection.cs`.

### Identity resolution as a first-class concern

Per the cross-service note on identity resolution above, every aggregate that has external system identifiers (e.g. `Player.MlbId`, `Team.Code`) must:

1. Persist the external ID in its `*Info` table with a unique index.
2. Expose an Application-layer query handler for lookup by that external ID, returning `ErrorOr<Aggregate>` (or a projection).
3. Expose the corresponding gRPC RPC on the service.

Composite-ID aggregates (`Season`, `TeamSeason`) do not need external-ID lookup tables — they are looked up by their natural composite key.

### Temporal Identity Period Pattern

Several aggregates in this repo hold attributes that are stable within a stretch of time but can change at a discrete point — team names, league structure, stadium operational status. The canonical pattern for modeling this is **temporal identity periods**: a child-entity collection of half-open intervals `[EffectiveFrom, EffectiveTo)` where exactly one period is open (`EffectiveTo == null`).

**When to use it:** any aggregate attribute that downstream consumers need to query at a historical date ("what was this team called in 1994?"). If an attribute only ever changes via a correction (a data-entry fix), use a simple mutable property instead. The period pattern is for attributes with a true time dimension — the old value was correct then, and the new value is correct now.

**Invariants (enforced by the aggregate, not the caller):**
- Non-empty: at least one period exists after creation.
- Exactly one open period (`EffectiveTo == null`) at all times.
- Contiguous: adjacent periods share an exact boundary (`period[i].EffectiveTo == period[i+1].EffectiveFrom`). No gaps.
- Non-overlapping and ordered by `EffectiveFrom`.
- `AddPeriod.effectiveFrom >= currentPeriod.EffectiveFrom` always.

**Future-dated changes:** services may choose to allow `effectiveFrom > today` when the domain warrants it (e.g., Team Service allows pre-announcing a rebrand). Services that model reactive facts (e.g., Player status — a player cannot be declared Retired before it happens) should block future dates. Document the choice in the service CLAUDE.md.

**Read contract:** consumers always use a date-anchored query (`GetXOn(id, date)`) rather than assuming the open period equals the current calendar identity. The open period is the *terminal* identity (it will remain in effect until explicitly closed), but if future-dated changes are allowed it may not yet be in effect.

**Persistence:** `(entity_id, effective_from)` index for range scans; `(entity_id) WHERE effective_to IS NULL` partial index for the common "current" lookup.

**Services using this pattern:**
- `TeamService` → `TeamIdentityPeriod` (city, nickname, abbreviation)
- `LeagueService` → conference/division activation periods
- `PlayerService` → `PlayerStatusPeriod` (a simpler variant — status only, no future-dating)

---

### Pre-production posture

Like `FinancialReferences`, this repo is greenfield with no live consumers. **Breaking changes are cheap.** Prefer the correct domain model over backward compatibility. Rename fields, restructure aggregates, change proto contracts, drop and recreate tables — all acceptable while we are still shaping the foundations.

---

## Cross-service domain notes

- **Identity resolution** is a recurring theme:
  - Most domain objects (Player, League, Team, Stadium, etc.) have a **local GUID ID** that is the canonical identifier internal services use to reference them.
  - Each service must **also** support lookup by relevant **external system identifiers** (e.g. MLB player ID, team code/abbreviation, third-party feed IDs). Ingestion pipelines arrive with these external IDs and need a single place to canonicalize them to our local GUIDs.
  - **Exceptions: composite IDs.** Some objects are naturally identified by a composite of other IDs rather than a standalone GUID. For example, a `Season` may be identified by `(LeagueId, Year)` (exact shape TBD), and a `TeamSeason` is identified by `(TeamId, SeasonId)`. These do not get their own GUID and do not need external-ID lookup tables — they are derived from the IDs of their components.
- **Historical correctness** matters across all services. Predictions and bets are evaluated against the state of the world *at the time of the game*, not today. League structure, team alignments, and stadium operational status all need to be queryable by date or season.
- **Scope discipline:** these services own *reference* data only. Live game results, box scores, play-by-play, rosters, and odds are explicitly out of scope and belong to separate services to be designed later.

---

## Related Repositories

When working in this repo you will frequently need context from two companion repositories. Read their CLAUDE.md files before making changes that touch contracts or messaging infrastructure.

### `Baseball.Contracts` — `/Users/brodyschwartz/RiderProjects/Baseball.Contracts/`

**CLAUDE.md:** `/Users/brodyschwartz/RiderProjects/Baseball.Contracts/CLAUDE.md`

Single source of truth for all cross-service contracts:
- **gRPC `.proto` files** for every service's RPCs (`player/v1/player_service.proto`, etc.).
- **C# event records** and `OutboxEventType` string constants for every domain event published to Kafka.
- Published as **GitHub Packages** (NuGet + raw protos). Services in this repo consume them as versioned `PackageReference` entries — never copy-paste contract definitions here.

When a service needs a new RPC or event shape, the change goes to `Baseball.Contracts` first, a new package version is published, then the consuming service bumps its reference. The `OutboxEventTypeAttribute` discriminators on domain events in this repo **must** match the string constants in the corresponding `Baseball.Contracts.<Service>.Events` package.

### `Baseball.SharedKernel` — `/Users/brodyschwartz/RiderProjects/Baseball.SharedKernel/`

**Messaging.Tests CLAUDE.md:** `/Users/brodyschwartz/RiderProjects/Baseball.SharedKernel/Messaging.Tests/CLAUDE.md`

Shared Kafka messaging infrastructure consumed by all reference-data services:
- `KafkaEventPublisher` — serializes `KafkaEnvelope<T>` payloads and produces to Confluent Kafka.
- `KafkaConsumerWorker<T>` (`BackgroundService`) — consume loop with 3-attempt retry + backoff, DLQ routing on terminal failure, and per-message DI scope management.
- `KafkaEnvelope<T>` — wire envelope carrying `EventId`, `EventType`, `OccurredAt`, `SchemaVersion`, and `Payload`.

Services in this repo reference the `Baseball.SharedKernel.Messaging` package (also a GitHub Package). Do not reimplement publisher/consumer logic inline — extend or configure the shared workers instead.

---

## Development Roadmap

This section tracks what to build next and why. Update it as phases complete.

### Phase 1 — Complete reference services (current phase)

Player Service and Team Service are done. The remaining three reference services have two waves based on inter-service dependencies.

#### Wave 1A — Build in any order (no inter-service dependencies)

These three services are structurally independent: they own entities that carry no foreign keys to sibling services.

---

##### League Service

**Status:** Unbuilt.

**Domain model:**

```
League (AggregateRoot<LeagueId>)
├── Name              (string)
├── Abbreviation      (string, e.g. "MLB", "NPB", "KBO")
├── ExternalIds       (collection of LeagueExternalId value objects)
└── Conferences       (collection of Conference child entities)
    └── Conference (Entity<ConferenceId>)
        ├── Name
        └── Divisions (collection of Division child entities)
            └── Division (Entity<DivisionId>)
                └── Name
```

Leagues, conferences, and divisions are **versioned/historical** — the structure in effect for a given season matters for backtesting. Model this with an `EffectiveFrom` / `EffectiveTo` range on the conference and division nodes (same temporal pattern as `PlayerStatusPeriod`). This lets callers ask "what was the AL East structure in 1993?" and get the correct answer.

**Commands:**

| Command | Notes |
|---|---|
| `RegisterLeague` | Name, abbreviation. Raises `LeagueRegistered`. |
| `AddConference` | `(leagueId, name, effectiveFrom)`. Raises `ConferenceAdded`. |
| `AddDivision` | `(conferenceId, name, effectiveFrom)`. Invariant: conference must belong to same league. Raises `DivisionAdded`. |
| `RenameLeague` | Raises `LeagueRenamed`. |
| `RenameConference` | Raises `ConferenceRenamed`. |
| `RenameDivision` | Raises `DivisionRenamed`. |
| `DeactivateConference` | Sets `EffectiveTo`. Invariant: all child divisions must also be deactivated first (or deactivated in same operation). Raises `ConferenceDeactivated`. |
| `DeactivateDivision` | Sets `EffectiveTo`. Raises `DivisionDeactivated`. |
| `AssignLeagueExternalId` | `(source, value)`. Same conflict semantics as `PlayerExternalId`. |
| `RemoveLeagueExternalId` | `(source)`. |

**Queries:**

| Query | Notes |
|---|---|
| `GetLeagueById(LeagueId)` | Full structure snapshot (all conferences + divisions with their ranges). |
| `GetLeagueByExternalId(source, value)` | Identity resolution. |
| `GetLeagueStructureOn(LeagueId, DateOnly)` | Returns only the conferences/divisions active on that date. Primary read path for Season Service. |
| `GetAllLeagues` | Summary list (no nested structure). |
| `GetDivisionById(DivisionId)` | Used by Season Service to validate division membership. |

**Domain events (topic `ref.baseball.leagues`):**

| Event | Discriminator |
|---|---|
| `LeagueRegistered` | `league.registered` |
| `ConferenceAdded` | `league.conference-added` |
| `DivisionAdded` | `league.division-added` |
| `LeagueRenamed` | `league.renamed` |
| `ConferenceRenamed` | `league.conference-renamed` |
| `DivisionRenamed` | `league.division-renamed` |
| `ConferenceDeactivated` | `league.conference-deactivated` |
| `DivisionDeactivated` | `league.division-deactivated` |
| `LeagueExternalIdAssigned` | `league.external-id-assigned` |
| `LeagueExternalIdRemoved` | `league.external-id-removed` |

**Design notes:**
- `LeagueExternalIdSource` enum v1: `MlbStatsApi`, `Retrosheet`. Same extensibility pattern as `PlayerExternalIdSource`.
- The aggregate nests conferences inside the league root (not separate aggregates) because structural queries always need the whole hierarchy and there is no meaningful edit concurrency between conferences within a league. If this grows to thousands of divisions (MiLB) reconsider.
- `GetLeagueStructureOn` is the hot read path for the Season Service — optimize it with a partial index on `effective_to IS NULL` for the "current structure" common case.

---

##### Team Service

**Status:** Complete. All four layers scaffolded, EF Core initial migration in place. See **`TeamService/CLAUDE.md`** for the full spec.

**Key design decision:** Team identity attributes (city, nickname, abbreviation) live in a `TeamIdentityPeriod` child-entity collection — not directly on the aggregate root — using the **Temporal Identity Period Pattern** (see Architecture Patterns above). This enables the canonical historical query: "what was `TeamId=X` called on date Y?" with a stable GUID across relocations and rebrands (Expos → Nationals, Pilots → Brewers, etc.).

**Primary read contract for downstream services:**
- `GetTeamIdentityOn(TeamId, DateOnly)` — returns the period-correct name/abbreviation for any historical date.
- Deterministic identity resolution: `GetTeamByExternalId(source, value)`.
- Fuzzy resolution: `ResolveTeamByName(name, asOfDate?, limit)` via `pg_trgm`.

**Domain events topic:** `ref.baseball.teams`. Partition key: `TeamId`.

---

##### Stadium Service

**Status:** Unbuilt.

**Domain model:**

```
Stadium (AggregateRoot<StadiumId>)
├── Name              (string)
├── Location          (ValueObject: City, State/Region?, Country)
├── OpenedOn          (DateOnly, required)
├── ClosedOn          (DateOnly?, null = still active)
├── Type              (StadiumType enum: OpenAir, FixedRoof, RetractableRoof)
├── Orientation       (StadiumOrientation enum: N, NE, E, SE, S, SW, W, NW — home plate direction)
├── PlayingSurface    (PlayingSurfaceType enum: NaturalGrass, ArtificialTurf, Hybrid)
├── Elevation         (int, feet above sea level — park factor input)
├── Capacity          (int?, nullable)
├── Dimensions        (ValueObject: LeftField, LeftCenter?, Center, RightCenter?, RightField — feet)
└── ExternalIds       (collection of StadiumExternalId value objects)
```

**Commands:**

| Command | Notes |
|---|---|
| `RegisterStadium` | All fields. Raises `StadiumRegistered`. |
| `UpdateStadiumAttributes` | Name, surface, capacity, dimensions. Raises `StadiumAttributesUpdated`. |
| `CloseStadium` | Sets `ClosedOn`. Invariant: must be after `OpenedOn`. Raises `StadiumClosed`. |
| `AssignStadiumExternalId` | `(source, value)`. Raises `StadiumExternalIdAssigned`. |
| `RemoveStadiumExternalId` | `(source)`. Raises `StadiumExternalIdRemoved`. |

**Queries:**

| Query | Notes |
|---|---|
| `GetStadiumById(StadiumId)` | Canonical lookup. |
| `GetStadiumsByIds(IEnumerable<StadiumId>)` | Batch for Season Service hydration. |
| `GetStadiumByExternalId(source, value)` | Identity resolution. |
| `WasStadiumActiveOn(StadiumId, DateOnly)` | Returns bool — used by Season Service when scheduling a game. |
| `GetAllStadiums(includeClosedStadiums?)` | List. |

**Domain events (topic `ref.baseball.stadiums`):**

| Event | Discriminator |
|---|---|
| `StadiumRegistered` | `stadium.registered` |
| `StadiumAttributesUpdated` | `stadium.attributes-updated` |
| `StadiumClosed` | `stadium.closed` |
| `StadiumExternalIdAssigned` | `stadium.external-id-assigned` |
| `StadiumExternalIdRemoved` | `stadium.external-id-removed` |

**Design notes:**
- `Dimensions` is a value object with nullable `LeftCenter` and `RightCenter` — some older parks have no recorded intermediate dimensions.
- `Elevation` is load-bearing for park-factor models: Coors Field at 5,280 ft vs. a sea-level park meaningfully changes expected run environment. Store as an integer feet value; the prediction layer does the physics.
- `StadiumExternalIdSource` enum v1: `MlbStatsApi`, `Retrosheet`.

---

#### Wave 1B — Season Service (build after Wave 1A complete)

The Season Service binds the other four services together into a season-level view. It references `LeagueId`, `TeamId`, `DivisionId`, and `StadiumId` as foreign references (stored as GUID columns; no FK joins across service boundaries). It validates their existence at command time by calling the relevant sibling service via gRPC.

**Status:** Unbuilt.

**Domain model:**

```
Season (AggregateRoot<SeasonId>)   — SeasonId is composite: (LeagueId, Year)
├── LeagueId              (reference)
├── Year                  (int)
├── TeamSeasons           (collection of TeamSeason child entities)
│   └── TeamSeason (Entity — no separate ID beyond SeasonId+TeamId)
│       ├── TeamId        (reference)
│       ├── DivisionId    (reference; must be a division within the league)
│       └── ConferenceId  (reference; derived from DivisionId, stored for query convenience)
└── ScheduledGames        (collection of ScheduledGame child entities)
    └── ScheduledGame (Entity<ScheduledGameId>)
        ├── HomeTeamId    (reference; must be a TeamSeason in this Season)
        ├── AwayTeamId    (reference; must be a TeamSeason in this Season; ≠ HomeTeamId)
        ├── StadiumId     (reference)
        ├── ScheduledAt   (DateTimeOffset)
        └── GameType      (GameType enum)
```

**`SeasonId` is composite** — `(LeagueId, Year)` uniquely identifies a season. No standalone GUID. Stored as a compound PK.

**`GameType` enum:** `SpringTraining`, `RegularSeason`, `WildCard`, `DivisionSeries`, `ChampionshipSeries`, `WorldSeries`, `AllStar`.

**Commands:**

| Command | Notes |
|---|---|
| `CreateSeason` | `(leagueId, year)`. Validates league exists via LeagueService. Raises `SeasonCreated`. |
| `AddTeamToSeason` | `(leagueId, year, teamId, divisionId)`. Validates team exists, division is active in this league on season's opening day. Raises `TeamAddedToSeason`. |
| `RemoveTeamFromSeason` | `(leagueId, year, teamId)`. Invariant: no scheduled games for this team in the season. Raises `TeamRemovedFromSeason`. |
| `ScheduleGame` | `(leagueId, year, homeTeamId, awayTeamId, stadiumId, scheduledAt, gameType)`. Both teams must be in this season's `TeamSeasons`. Stadium must have been active on `scheduledAt` date (call StadiumService `WasStadiumActiveOn`). Raises `GameScheduled`. |
| `RescheduleGame` | `(scheduledGameId, newScheduledAt)`. Raises `GameRescheduled`. |
| `CancelGame` | `(scheduledGameId)`. Raises `GameCancelled`. |

**Queries:**

| Query | Notes |
|---|---|
| `GetSeason(leagueId, year)` | Full season: team alignment + full schedule. |
| `GetTeamSeason(teamId, leagueId, year)` | A single team's division assignment + their game slate. |
| `GetScheduledGame(scheduledGameId)` | Single game lookup. |
| `GetSeasonSchedule(leagueId, year, gameType?)` | All games in a season, optionally filtered by type. |
| `GetTeamSchedule(teamId, leagueId, year, gameType?)` | A team's games (home + away). |
| `GetGamesOnDate(leagueId, year, date)` | Games scheduled for a specific calendar date. |
| `GetMostRecentSeason(leagueId)` | Latest year with at least one scheduled game. |

**Domain events (topic `ref.baseball.seasons`):**

| Event | Discriminator |
|---|---|
| `SeasonCreated` | `season.created` |
| `TeamAddedToSeason` | `season.team-added` |
| `TeamRemovedFromSeason` | `season.team-removed` |
| `GameScheduled` | `season.game-scheduled` |
| `GameRescheduled` | `season.game-rescheduled` |
| `GameCancelled` | `season.game-cancelled` |

**Design notes:**
- Cross-service calls (validate league, team, stadium) happen in command handlers — call the gRPC service and return `Error.Validation` if the referenced entity doesn't exist or isn't active. Use generated gRPC clients from `Baseball.Contracts`.
- `ScheduledGame` volume is high (MLB alone is ~2,430 regular season games/year plus pre/post season). The `scheduled_games` table needs indexes on `(home_team_id)`, `(away_team_id)`, `(stadium_id)`, and `(scheduled_at::date)` in addition to the aggregate's compound PK. Use EF configurations to declare these.
- The `GameScheduled` event is the key integration event — downstream services (Game Data Service, Prediction Service) subscribe to it to know that a game slot exists before live data arrives.

---

### Phase 2 — Game Data Service

**Prerequisite:** Phase 1 complete (needs `ScheduledGameId` from Season Service as a foreign key).

This service is the **source of truth for what happened in a game** — box scores, line scores, play-by-play — both loaded historically in bulk and streamed in live.

**Core design decisions (to be made during design phase):**

1. **Immutability vs. mutability of play-by-play.** Historical ingestion can load a complete game atomically. Live ingestion arrives event-by-event. The domain model needs to handle both without a seam. Options: event-sourced `Game` aggregate (each play is a domain event), or a mutable aggregate with append-only `Plays` collection. Lean toward **event-sourced** because the prediction layer will want to replay game state at any point in time.

2. **Game state machine.** A game transitions: `Scheduled → InProgress → Final` (plus `Postponed`, `Suspended`, `Cancelled`). The Game Data Service maintains this state; the Season Service's `ScheduledGame` only holds the schedule slot.

3. **Denormalization.** Box-score-level stats (innings pitched, hits, RBIs, etc.) are derived from play-by-play but are expensive to recompute. Store both the raw play stream and the derived box score. The box score is a read-model projection updated as plays arrive.

4. **Historical bulk ingestion API.** Needs a `LoadCompletedGame` command that accepts a full game payload (all plays + final box score) in one call, for backfilling from Retrosheet / MLB Stats API. This is in addition to the incremental live-streaming path.

**Sketch of aggregate:**

```
Game (AggregateRoot<GameId>)
├── ScheduledGameId   (reference to Season Service)
├── Status            (GameStatus enum)
├── Plays             (append-only collection of Play child entities)
│   └── Play (Entity<PlayId>)
│       ├── Inning, TopBottom, Outs (before play)
│       ├── BatterId, PitcherId     (references to Player Service)
│       ├── PlayType, PlayResult    (enums)
│       └── OccurredAt
└── BoxScore          (read-model projection, updated as plays arrive)
```

**Kafka integration:** Subscribes to `ref.baseball.seasons` (`season.game-scheduled`) to know when a new game slot exists. Publishes to `game.baseball.events` (topic TBD) as plays arrive — downstream prediction services subscribe.

---

### Phase 3 — Prediction Service

**Prerequisite:** Phase 2 complete (needs historical game data as training input).

A model-agnostic prediction layer. Key design requirements:

- **Multiple models:** The service must support registering and running multiple prediction models (e.g., logistic regression baseline, XGBoost ensemble, neural net). Each model is versioned and independently deployable.
- **Prediction targets:** Initially, game outcome (win/loss probability per team). Eventually, player-level predictions (ERA, batting average over next N games, etc.).
- **Benchmarking:** Offline evaluation pipeline — given a date range, run model M against historical games where the outcome is known, compute accuracy/calibration metrics. Store benchmark runs and results for comparison.
- **Model registry:** A `ModelRegistry` stores model metadata (name, version, hyperparameters, training date, feature set). Predictions reference the model version that produced them.
- **Feature pipeline:** Models consume features derived from Game Data + reference services. The feature engineering layer reads from Kafka (or the Game Data read models directly) and materializes feature vectors per (game, team/player) into a feature store (timescaleDB or Redis — TBD).

**Rough components:**
```
ModelRegistry           — CRUD for model versions and metadata
FeaturePipeline         — subscribes to game events, materializes features
PredictionEngine        — runs a model against a feature vector, stores result
BenchmarkRunner         — offline evaluation against historical data
PredictionStore         — read model: predictions by game/model/target
```

---

### Phase 4 — Live Inference Service

**Prerequisite:** Phase 3 (trained models), Phase 2 live streaming path.

A thin real-time layer on top of Prediction Service:

- Subscribes to `game.baseball.events` for live play-by-play.
- On each play event, materializes updated features and calls the active model(s) via the Prediction Engine.
- Stores the latest prediction per game (win probability updated after each half-inning or each pitch, depending on model latency).
- Exposes a queryable gRPC endpoint: `GetLiveWinProbability(gameId)` → current win probability for each team.
- Optionally publishes `prediction.updated` events downstream (for odds/betting consumers).

**Key design constraint:** Latency budget is tight — live predictions need to arrive before the next pitch. Keep the hot path (feature materialization → inference → publish) under 500 ms p95. This likely means the feature pipeline is in-process or co-located, not a separate network hop.

---

### Implementation order summary

```
Phase 0 (parallel, start now):  ImportService scaffold
Phase 1A (parallel):  LeagueService  |  TeamService  |  StadiumService
Phase 1B (sequential, after 1A): SeasonService
Phase 2:  GameDataService
Phase 3:  PredictionService
Phase 4:  LiveInferenceService
```

Each service in Phase 1A follows exactly the same scaffold as `PlayerService`. Use it as the reference implementation.

---

## Supporting Services

### Import Service

**CLAUDE.md:** `ImportService/CLAUDE.md`

**Status:** Stub exists. Domain and Application layers pending. Build Phase 1 targets league import.

Administrative data-ingestion service. Parses structured files (CSV phase 1, external API calls phase 2) and drives each row through a typed importer pipeline that calls the authoritative reference-service gRPC commands. This is the **ingestion pipeline** for seeding all reference data — it is how the system gets populated with leagues, teams, players, stadiums, and seasons.

**Key design decisions (deviations from reference-service pattern):**
- **HTTP Minimal API, not gRPC.** File upload is the primary intake path; gRPC is unsuitable for multipart streaming.
- **No Kafka / outbox.** Import lifecycle events are internal operational concerns. No downstream service subscribes to them. The `Baseball.Messaging` package is not referenced.
- **Two aggregate roots** (`ImportJob` + `ImportRow`) rather than a single root with a child-entity collection, because rows must be queried independently by the polling worker and jobs can have thousands of rows.

**Parsing is source-specific; importing is entity-specific.** `ICsvParser<TRowDto>` implementations know the column layout for one `(source, entity)` pair and produce a neutral DTO. `IEntityImporter<TRowDto>` implementations know which gRPC commands to call for one entity type and are source-agnostic. New sources add parsers only; new entities add both a parser and an importer.

**Import ordering** is enforced by a static entity-priority map (`League=1`, `Conference=2`, `Division=3`, `Team=4`, `Stadium=4`, `Season=5`, `TeamSeason=6`, `ScheduledGame=7`). The polling worker does not dispatch rows at priority N while rows at priority < N remain unresolved.

**API-driven imports (future):** The `IImportSource` abstraction documents the seam where CSV file intake can be replaced by external API polling. Fully documented in `ImportService/CLAUDE.md`; not implemented in Phase 1.
