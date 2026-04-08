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

- **`Entity<TId>`** and **`AggregateRoot<TId>`** base classes. Aggregate roots additionally hold a `_domainEvents` list and expose `Raise(IDomainEvent)` / `PullDomainEvents()`.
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

### Dependency injection

- Each layer exposes a single `DependencyInjection.cs` static class with an `Add<Layer>(this IServiceCollection)` extension method. The service's `Program.cs` calls `AddDomain()`, `AddApplication()`, `AddInfrastructure(config)`, and `AddPresentation()` in order.
- Handlers, validators, repositories, mappers, and rehydrators are all registered by assembly scan in their respective `DependencyInjection.cs`.

### Identity resolution as a first-class concern

Per the cross-service note on identity resolution above, every aggregate that has external system identifiers (e.g. `Player.MlbId`, `Team.Code`) must:

1. Persist the external ID in its `*Info` table with a unique index.
2. Expose an Application-layer query handler for lookup by that external ID, returning `ErrorOr<Aggregate>` (or a projection).
3. Expose the corresponding gRPC RPC on the service.

Composite-ID aggregates (`Season`, `TeamSeason`) do not need external-ID lookup tables — they are looked up by their natural composite key.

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
