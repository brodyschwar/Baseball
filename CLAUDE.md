# Baseball Predictions — Reference Services Plan

## Context

We are decomposing a monolithic `BaseballReferenceDataServer` into focused reference-data microservices. Reference data is the slowly-changing, authoritative "what exists in baseball" data that downstream prediction, odds, and betting services rely on. The legacy domain contains: `League` (with `Conference`/`Division` children), `Team`, `Player`, `Stadium`, `Season` (with `TeamSeason` and `ScheduledGame` children), plus supporting enums.

Services must answer: what leagues/conferences/divisions exist and how are they structured historically? Which teams play where each season? Who are the players and how do we resolve feed names to canonical IDs? What are a stadium's physical characteristics? What is the schedule for a given season?

## Proposed Services

| Service | Owns | Status |
|---|---|---|
| LeagueService | `League`, `Conference`, `Division` | Unbuilt — see `LeagueService/CLAUDE.md` |
| TeamService | `Team`, `TeamIdentityPeriod` | **Complete** — see `TeamService/CLAUDE.md` |
| PlayerService | `Player`, `PlayerStatusPeriod` | **Complete** — see `PlayerService/CLAUDE.md` |
| StadiumService | `Stadium` | Unbuilt — see `StadiumService/CLAUDE.md` |
| SeasonService | `Season`, `TeamSeason`, `ScheduledGame` | Unbuilt — see `SeasonService/CLAUDE.md` |

## Architecture Patterns

**Stack:** .NET 10 / C#, PostgreSQL via Npgsql EF Core 10, gRPC (`Grpc.AspNetCore`) + JSON transcoding, Serilog, FluentValidation, ErrorOr. In-house CQRS (no MediatR). Outbox → Kafka.

### Project layout (per service)

```
<ServiceName>/
├── Domain/             # Pure domain — zero framework references
│   ├── <Aggregate>/    # Aggregate roots, child entities, domain events
│   ├── ValueObjects/   # Strongly-typed IDs and value objects
│   ├── Enums/
│   └── Events/         # IDomainEvent + OutboxEventTypeAttribute implementations
├── Application/        # Use case orchestration — depends on Domain only
│   ├── Abstractions/   # ICommand/IQuery, IRepository, IUnitOfWork, IApplicationDbContext
│   ├── <Aggregate>/<UseCase>/  # Command/query, handler, FluentValidation validator
│   └── DependencyInjection.cs
├── Infrastructure/     # EF Core, persistence, outbox, external integrations
│   ├── Persistence/    # *PersistenceModel, *Mapper, *Rehydrator, *Repository, DbContext
│   ├── Outbox/         # OutboxMessage, OutboxPollingPublisher (BackgroundService → Kafka)
│   └── DependencyInjection.cs
└── Presentation/       # gRPC services, interceptors, Program.cs
```

### Key patterns

- **Builder or static factory** for aggregate construction. Private constructor enforces that aggregates can only be built through the defined entry point. Separate `Rehydrate` path (no events raised).
- **Strongly-typed IDs:** `record struct FooId(Guid Value)` with `.New()` / `.From(Guid)`. Composite IDs (e.g. `SeasonId(LeagueId, Year)`) are value objects with structural equality.
- **ErrorOr<T>** on every handler. Expected failures return `Error.NotFound/Validation/Conflict`. Exceptions are for true bugs only.
- **Persistence models separate from domain.** EF maps flat `*PersistenceModel` DTOs. Hand-written `*Mapper` (domain → persistence) and `*Rehydrator` (persistence → domain via builder/factory) keep EF out of the domain.
- **IPersistenceSynchronizer** pattern: repositories flush tracked state into the DbContext before `SaveChangesAsync`. `IUnitOfWork.SaveChangesAsync` is atomic — aggregate mutations and outbox messages commit in one DB transaction.
- **Outbox pattern:** `OutboxMessage(Id, EventType, Payload, OccurredAt, ProcessedAt?)`. `OutboxPollingPublisher` polls and dispatches to Kafka. Topic convention: `ref.baseball.<aggregate>`. Partition key: aggregate ID.
- **`OutboxEventTypeAttribute`** on each domain event — stable string discriminator decoupled from .NET type name. Must match the `*EventTypes.*` constants in `Baseball.Contracts`.
- **gRPC services are thin:** translate proto ↔ commands/queries, dispatch, map `ErrorOr` → `RpcException`. Interceptor chain: `ExceptionMappingInterceptor` (single-tenant; no auth or tenant interceptors for reads).
- **Identity resolution is first-class.** Aggregates with external IDs expose a dedicated lookup query (`GetXByExternalId`) backed by a unique index on `(source, value)`. See each service CLAUDE.md for details.

### Temporal Identity Period Pattern

Used when an attribute needs point-in-time historical queries ("what was this team called in 1994?"). Models a child-entity collection of half-open intervals `[EffectiveFrom, EffectiveTo)` with exactly one open period (`EffectiveTo == null`) at all times. Invariants: non-empty, exactly one open period, contiguous, non-overlapping, ordered.

Services using this: `TeamService` → `TeamIdentityPeriod`; `LeagueService` → conference/division activation spans; `PlayerService` → `PlayerStatusPeriod` (no future-dating).

### Kestrel dual-port configuration

Every service listens on two ports — HTTP/2 for gRPC, HTTP/1.1 for JSON transcoding. A single port cannot serve both without TLS.

| Service | gRPC (HTTP/2) | REST / Transcoding (HTTP/1) |
|---|---|---|
| LeagueService | 5100 | 5101 |
| PlayerService | 5200 | 5201 |
| TeamService | 5300 | 5301 |
| StadiumService | 5400 | 5401 |
| SeasonService | 5500 | 5501 |

Do **not** use `EndpointDefaults: Http2` — that breaks transcoding. Cross-service gRPC clients must point at the gRPC port.

### Dependency injection

Each layer has a `DependencyInjection.cs` with an `Add<Layer>()` extension. `Program.cs` calls `AddDomain()`, `AddApplication()`, `AddInfrastructure(config)`, `AddPresentation()`. Registration by assembly scan.

---

### Pre-production posture

Greenfield with no live consumers. **Breaking changes are cheap.** Prefer the correct domain model over backward compatibility. Rename fields, restructure aggregates, change contracts, drop tables — all acceptable.

---

## Cross-Service Notes

- **Canonical IDs are local GUIDs.** Every service also supports lookup by external system IDs (MLB Stats API, Retrosheet, etc.) for ingestion pipelines. Composite-key aggregates (`Season`, `TeamSeason`) are the exception — no standalone GUID needed.
- **Historical correctness matters.** League structure, team alignments, and stadium status must be queryable by date or season for backtesting prediction models.
- **Scope discipline:** these services own *reference* data only. Live results, box scores, rosters, and odds belong to future services.

---

## Related Repositories

**`Baseball.Contracts`** — `/Users/brodyschwartz/RiderProjects/Baseball.Contracts/` — single source of truth for all gRPC `.proto` files and Kafka event records. Published as GitHub Packages. Changes go here first; consuming services bump the package reference. See `Baseball.Contracts/CLAUDE.md`.

**`Baseball.SharedKernel`** — `/Users/brodyschwartz/RiderProjects/Baseball.SharedKernel/` — shared Kafka messaging infrastructure (`KafkaEventPublisher`, `KafkaConsumerWorker<T>`, `KafkaEnvelope<T>`). Do not reimplement inline.

---

## Development Roadmap

### Phase 1 — Complete reference services (current phase)

**Wave 1A** (independent, build in any order):

- **LeagueService** — `League`, `Conference`, `Division` with temporal activation periods. Full spec in `LeagueService/CLAUDE.md`. Key consumer: SeasonService (`GetLeagueStructureOn`, `GetDivisionById`). Kafka topic: `ref.baseball.leagues`.
- **StadiumService** — flat aggregate; no temporal periods; no alias ledger. Mutable: name, surface, capacity, dimensions. Immutable: location, elevation, orientation, type. Key query: `WasStadiumActiveOn` (hot path for SeasonService). Kafka topic: `ref.baseball.stadiums`. Full spec in `StadiumService/CLAUDE.md`.

**Wave 1B** (after Wave 1A):

- **SeasonService** — integration hub: binds LeagueId, TeamId, DivisionId, StadiumId into a season. Two aggregate roots (`Season` + `ScheduledGame` — separated for volume reasons). Cross-service gRPC validation at command time. Kafka topic: `ref.baseball.seasons`. Full spec in `SeasonService/CLAUDE.md`.

### Phase 2 — Game Data Service

Prerequisite: Phase 1 (`ScheduledGameId` is the foreign key anchor). Source of truth for box scores, line scores, play-by-play. Key open questions: event-sourced vs. mutable aggregate; historical bulk ingestion (`LoadCompletedGame`); denormalized box score projection. Subscribes to `ref.baseball.seasons` (`season.game-scheduled`).

### Phase 3 — Prediction Service

Prerequisite: Phase 2. Model-agnostic: multiple versioned models, offline benchmarking, feature pipeline materializing vectors per (game, team/player) from Kafka into a feature store (TimescaleDB or Redis TBD).

### Phase 4 — Live Inference Service

Prerequisite: Phase 3 + Phase 2 live streaming. Hot path: play event → feature update → inference → publish. Latency budget: < 500 ms p95. Exposes `GetLiveWinProbability(gameId)`.

---

## Supporting Services

### Import Service

**CLAUDE.md:** `ImportService/CLAUDE.md`. HTTP Minimal API (not gRPC) for file upload. No Kafka/outbox. Two aggregate roots: `ImportJob` + `ImportRow`. Source-specific `ICsvParser<TRowDto>` implementations + entity-specific `IEntityImporter<TRowDto>` implementations. Import ordering enforced by priority map (League=1 … ScheduledGame=7). Phase 1 target: league import.
