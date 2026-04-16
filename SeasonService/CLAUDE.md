# CLAUDE.md — Season Service

The Season Service is the integration hub of Phase 1. It binds teams, leagues, stadiums, and game schedules into the season-level view that downstream prediction, odds, and data-ingestion services depend on. It holds no reference data of its own — every meaningful entity it references (league, team, division, stadium) lives in a sibling service. Its value is in asserting the relationships between those entities for a given year and making those relationships efficiently queryable.

Out of scope: live game results, box scores, play-by-play, roster management, player tracking, odds, and betting.

---

## Architecture

**Clean Architecture + DDD + CQRS**, per the repo-wide conventions in root CLAUDE.md. Dependency rule: Domain ← Application ← Infrastructure ← Presentation.

**Tech stack:** .NET 10 / C#, PostgreSQL via Npgsql EF Core 10, gRPC (`Grpc.AspNetCore`) + JSON transcoding (`Microsoft.AspNetCore.Grpc.JsonTranscoding`), Serilog, FluentValidation, ErrorOr.

**Auth / tenancy:** No auth interceptor. Reads are open; write auth deferred to a later phase. Single-tenant (global baseball reference data). Single `ExceptionMappingInterceptor` in the gRPC pipeline.

**Ports:**

| Endpoint | URL | Protocol |
|---|---|---|
| gRPC | `http://localhost:5500` | HTTP/2 |
| REST / JSON transcoding | `http://localhost:5501` | HTTP/1.1 |

See root CLAUDE.md → *Kestrel endpoint configuration* for the dual-endpoint rationale.

**Cross-service gRPC endpoints** (configured under `ServiceEndpoints` in `appsettings.json`):

| Service | gRPC address |
|---|---|
| LeagueService | `http://localhost:5100` |
| TeamService | `http://localhost:5300` |
| StadiumService | `http://localhost:5400` |

**Notable deviations from root conventions:**
- **Two aggregate roots** instead of one: `Season` (owns `TeamSeason` child entities) and `ScheduledGame` (standalone). See Design Notes.
- **Static factory methods** instead of nested Builder classes for aggregate construction. See Design Notes.
- No `ISeasonRepository` / `IScheduledGameRepository` sub-interfaces — command handlers depend on the base `IRepository<T, TId>` directly. Cross-aggregate queries (team-in-season checks, game-count checks) are modeled as `IQuery<bool>` handlers rather than repository methods.
- User-visible query handlers (returning proto response types) are registered in the Presentation layer's `DependencyInjection.cs`, not the Application layer. The Application layer's DI only registers command handlers.

**Reference implementation:** `PlayerService`.

---

## Domain Model

### Aggregate: `Season` (root)

```
Season  (AggregateRoot<SeasonId>)
├── LeagueId        LeagueId          — foreign reference (owned by LeagueService)
├── Year            int
└── TeamSeasons     IReadOnlyList<TeamSeason>  — child entities; max ~35 entries
```

`const int MinYear = 1800` — enforced in `Create`.

**Factory methods:**

| Method | Return type | Notes |
|---|---|---|
| `Season.Create(LeagueId, int year)` | `ErrorOr<Season>` | `year >= MinYear`. Raises `SeasonCreated`. |
| `Season.Rehydrate(SeasonId, IEnumerable<TeamSeason>)` | `Season` | Rebuilds from persistence. No events raised. |

**Mutating methods:**

| Method | Invariants | Event |
|---|---|---|
| `AddTeam(TeamId, DivisionId, ConferenceId)` | Team not already in season. | `TeamAddedToSeason` |
| `RemoveTeam(TeamId)` | Team must be present. Does **not** block on scheduled games — that guard is in the command handler. | `TeamRemovedFromSeason` |

**Read-only methods:** `ContainsTeam(TeamId) → bool`, `FindTeamSeason(TeamId) → TeamSeason?`

### Child entity: `TeamSeason`

```
TeamSeason  (Entity<TeamSeasonId>)
├── TeamId        TeamId        — derived from Id.TeamId; foreign reference
├── SeasonId      SeasonId      — derived from Id.SeasonId; back-reference
├── DivisionId    DivisionId    — foreign reference; immutable after construction
└── ConferenceId  ConferenceId  — foreign reference; denormalized from DivisionId for query convenience
```

No independent lifecycle. Immutable after construction. To change division/conference assignment, drop and re-add (pre-production posture).

### Aggregate: `ScheduledGame` (root)

```
ScheduledGame  (AggregateRoot<ScheduledGameId>)
├── SeasonId        SeasonId          — foreign reference (league_id + year)
├── HomeTeamId      TeamId            — foreign reference
├── AwayTeamId      TeamId            — foreign reference
├── StadiumId       StadiumId         — foreign reference
├── ScheduledAt     DateTimeOffset    — mutable via Reschedule
├── GameType        GameType          — immutable after creation
└── Status          GameStatus        — mutable (Scheduled | Postponed | Cancelled)
```

**Factory methods:**

| Method | Return type | Notes |
|---|---|---|
| `ScheduledGame.Schedule(SeasonId, TeamId homeTeamId, TeamId awayTeamId, StadiumId, DateTimeOffset, GameType)` | `ErrorOr<ScheduledGame>` | `homeTeamId ≠ awayTeamId`. Raises `GameScheduled`. |
| `ScheduledGame.Rehydrate(ScheduledGameId, SeasonId, TeamId, TeamId, StadiumId, DateTimeOffset, GameType, GameStatus)` | `ScheduledGame` | No events raised. |

**Mutating methods:**

| Method | Invariants | Event |
|---|---|---|
| `Reschedule(DateTimeOffset newScheduledAt)` | Game must not be `Cancelled`. | `GameRescheduled` |
| `Cancel()` | Game must not already be `Cancelled`. | `GameCancelled` |
| `MarkPostponed()` | Game must be `Scheduled`. | `GamePostponed` |

### Value objects

```
SeasonId         record struct (LeagueId LeagueId, int Year)  — composite; no standalone GUID
ScheduledGameId  record struct (Guid Value)                   — New() / From(Guid)
TeamSeasonId     record struct (TeamId TeamId, SeasonId SeasonId)  — composite
```

**Foreign reference value objects** (all `record struct (Guid Value)` with `From(Guid)` only):
`LeagueId`, `TeamId`, `DivisionId`, `ConferenceId`, `StadiumId`

### Enums

```
GameType:    SpringTraining=1 | RegularSeason=2 | WildCard=3 | DivisionSeries=4
             | ChampionshipSeries=5 | WorldSeries=6 | AllStar=7

GameStatus:  Scheduled=1 | Postponed=2 | Cancelled=3
```

---

## Commands

| Command | Notes |
|---|---|
| `CreateSeasonCommand(LeagueId, int Year)` | Calls `LeagueExistsQuery`. If league not found → `Error.NotFound`. If season already exists → `Error.Conflict`. Raises `SeasonCreated`. |
| `AddTeamToSeasonCommand(LeagueId, int Year, TeamId, DivisionId)` | Loads `Season`. Calls `GetDivisionQuery(divisionId)` to verify division belongs to this league and derive `ConferenceId`. Calls `TeamExistsQuery(teamId)`. Raises `TeamAddedToSeason`. |
| `RemoveTeamFromSeasonCommand(LeagueId, int Year, TeamId)` | Loads `Season`. Calls `AnyGamesForTeamInSeasonQuery` — `Error.Conflict` if any non-cancelled games exist. Then `season.RemoveTeam(teamId)`. Raises `TeamRemovedFromSeason`. |
| `ScheduleGameCommand(LeagueId, int Year, TeamId HomeTeamId, TeamId AwayTeamId, StadiumId, DateTimeOffset ScheduledAt, GameType)` | Loads `Season`. Checks both teams via `DoesSeasonContainTeamQuery`. Calls `WasStadiumActiveOnQuery(stadiumId, scheduledAt.Date)`. Creates `ScheduledGame.Schedule(...)`. Returns `ErrorOr<ScheduledGameId>`. Raises `GameScheduled`. |
| `RescheduleGameCommand(ScheduledGameId GameId, DateTimeOffset NewScheduledAt)` | Loads `ScheduledGame`. Calls `WasStadiumActiveOnQuery` for the new date. Calls `game.Reschedule(newScheduledAt)`. Raises `GameRescheduled`. |
| `CancelGameCommand(ScheduledGameId GameId)` | Loads `ScheduledGame`. Calls `game.Cancel()`. Raises `GameCancelled`. |
| `PostponeGameCommand(ScheduledGameId GameId)` | Loads `ScheduledGame`. Calls `game.MarkPostponed()`. Raises `GamePostponed`. |

---

## Queries

### Internal application queries

These queries are used by command handlers for cross-service and cross-aggregate checks. Handlers for the gRPC-backed queries live in `Infrastructure/Queries/`; DB-backed ones also live there using `ISeasonDbQueryContext`.

| Query | Handler | Notes |
|---|---|---|
| `LeagueExistsQuery(LeagueId)` | `LeagueExistsQueryHandler` | gRPC → `LeagueQueryService.GetLeagueById`. Returns `bool`. |
| `GetDivisionQuery(DivisionId)` | `GetDivisionQueryHandler` | gRPC → `LeagueQueryService.GetDivisionById`. Returns `DivisionDetail(DivisionId, ConferenceId, LeagueId)`. |
| `TeamExistsQuery(TeamId)` | `TeamExistsQueryHandler` | gRPC → `TeamQueryService.GetTeamById`. Returns `bool`. |
| `WasStadiumActiveOnQuery(StadiumId, DateOnly)` | `WasStadiumActiveOnQueryHandler` | gRPC → `StadiumQueryService.WasStadiumActiveOn`. Returns `bool`. |
| `SeasonExistsQuery(SeasonId)` | `SeasonExistsQueryHandler` | DB → `_context.Seasons.AnyAsync(league_id, year)`. Returns `bool`. |
| `DoesSeasonContainTeamQuery(SeasonId, TeamId)` | `DoesSeasonContainTeamQueryHandler` | DB → `_context.TeamSeasons.AnyAsync(...)`. Returns `bool`. |
| `AnyGamesForTeamInSeasonQuery(TeamId, SeasonId)` | `AnyGamesForTeamInSeasonQueryHandler` | DB → `_context.ScheduledGames.AnyAsync(...)` excluding `Cancelled`. Returns `bool`. |

### User-visible queries (gRPC)

Handlers for these queries return proto response types directly and are registered in `Presentation/DependencyInjection.cs`. Schedule queries bypass the Season aggregate and query `scheduled_games` directly via `ISeasonDbQueryContext` for performance.

| Query | Notes |
|---|---|
| `GetSeasonQuery(LeagueId, int Year)` | Returns season metadata + full `TeamSeason` list (no game list). |
| `GetSeasonScheduleQuery(LeagueId, int Year, GameType?)` | All games for a season, optionally filtered by type. Direct DB query. |
| `GetTeamSeasonQuery(TeamId, LeagueId, int Year)` | Team's division/conference assignment + full game slate (home and away). |
| `GetTeamScheduleQuery(TeamId, LeagueId, int Year, GameType?)` | Games for a single team, optionally filtered by type. Direct DB query. |
| `GetScheduledGameQuery(ScheduledGameId)` | Single game lookup. |
| `GetGamesOnDateQuery(LeagueId, int Year, DateOnly)` | All games scheduled for a given date. Uses date index on `scheduled_at`. |
| `GetMostRecentSeasonQuery(LeagueId)` | Highest `year` in `seasons` where `league_id = :leagueId` and at least one game exists. |
| `ListSeasonsByLeagueQuery(LeagueId)` | All seasons for a league as lightweight summaries (`league_id`, `year`, `team_count`), ordered by year ascending. Returns empty list when none exist. |

---

## Domain Events (topic `ref.baseball.seasons`)

Partition key: `"{leagueId:N}:{year}"` (GUID without hyphens, colon-separated from year).

| Event | Aggregate | Discriminator |
|---|---|---|
| `SeasonCreated` | `Season` | `season.created` |
| `TeamAddedToSeason` | `Season` | `season.team-added` |
| `TeamRemovedFromSeason` | `Season` | `season.team-removed` |
| `GameScheduled` | `ScheduledGame` | `season.game-scheduled` |
| `GameRescheduled` | `ScheduledGame` | `season.game-rescheduled` |
| `GameCancelled` | `ScheduledGame` | `season.game-cancelled` |
| `GamePostponed` | `ScheduledGame` | `season.game-postponed` |

`GameScheduled` is the key integration event. Its payload includes: `ScheduledGameId`, `LeagueId`, `Year`, `HomeTeamId`, `AwayTeamId`, `StadiumId`, `ScheduledAt`, `GameType`, `OccurredAt`.

**Outbox mapper:** `SeasonOutboxEventMapper` (in `Application/Mappers/`) maps domain events to their contract record types before outbox serialization.

---

## Infrastructure

### Persistence models

```
SeasonPersistenceModel
├── LeagueId     Guid   — part of compound PK (league_id)
├── Year         int    — part of compound PK
└── TeamSeasons  List<TeamSeasonPersistenceModel>

TeamSeasonPersistenceModel
├── TeamId       Guid   — part of compound PK (team_id, league_id, year)
├── LeagueId     Guid
├── Year         int
├── DivisionId   Guid
└── ConferenceId Guid

ScheduledGamePersistenceModel
├── Id           Guid   — PK
├── LeagueId     Guid   — FK composite part (→ seasons)
├── Year         int    — FK composite part
├── HomeTeamId   Guid
├── AwayTeamId   Guid
├── StadiumId    Guid
├── ScheduledAt  DateTimeOffset
├── GameType     int    — stored as int enum
└── Status       int    — stored as int enum
```

### EF configurations and indexes

**`SeasonConfiguration`:** Compound PK `(league_id, year)`. Has-many `TeamSeasons` with cascade delete.

**`TeamSeasonConfiguration`:** Compound PK `(team_id, league_id, year)`. FK to `seasons(league_id, year)`.

**`ScheduledGameConfiguration`** declares these indexes via `HasIndex(...)`:

```sql
ix_scheduled_games_season     ON scheduled_games (league_id, year, game_type, status)
ix_scheduled_games_home_team  ON scheduled_games (home_team_id, league_id, year)
ix_scheduled_games_away_team  ON scheduled_games (away_team_id, league_id, year)
ix_scheduled_games_stadium    ON scheduled_games (stadium_id)
ix_scheduled_games_date       ON scheduled_games (league_id, year, scheduled_at)
  -- PostgreSQL functional index on (scheduled_at::date) applied in migration
```

**`OutboxMessageConfiguration`:** Partial index `ix_outbox_messages_pending ON outbox_messages (occurred_at) WHERE processed_at IS NULL`.

### DbContext

```
ISeasonDbContext       — write interface (DbSets + SaveChangesAsync); used by repositories and UnitOfWork
ISeasonDbQueryContext  — read-only interface (IQueryable<T> properties via AsNoTracking()); used by query handlers
SeasonDbContext        — EF Core DbContext implementing both
```

### Repositories and unit of work

```
SeasonRepository         : SynchronizedRepository<Season, SeasonId, SeasonPersistenceModel>
ScheduledGameRepository  : SynchronizedRepository<ScheduledGame, ScheduledGameId, ScheduledGamePersistenceModel>
UnitOfWork               : IUnitOfWork  — synchronizes both repos, then SaveChangesAsync
```

`UnitOfWork.CommitAsync` catches `DbUpdateException` with `PostgresException` SQLSTATE `23505` (unique constraint) and returns `Error.Conflict`. Both repositories register as `IPersistenceSynchronizer` so the unit of work flushes both before the single `SaveChangesAsync` call.

The `SynchronizedRepository<T>` base class handles all aggregate tracking via internal `_pending`, `_cache`, and `_removables` dictionaries. `Synchronize()` maps aggregates to persistence models, writes outbox messages, then clears state.

`SeasonRepository.GetPersistenceModelAsync` filters on both columns of the compound key:
```csharp
.FirstOrDefaultAsync(s => s.LeagueId == id.LeagueId.Value && s.Year == id.Year, ct)
```

### Outbox pipeline

Domain events flow: `OutboxWriter` (in same EF transaction) → `OutboxPoller` (raw SQL with `FOR UPDATE SKIP LOCKED`) → `OutboxMessageDispatcher` → `OutboxRoute<TEvent>` → `IEventPublisher` (Kafka).

**`SeasonOutboxRouteRegistry`** registers all 7 event types to topic `TopicNames.Ref.Seasons`. Each route wraps the contract record in `KafkaEnvelope<T>` with `SchemaVersion = 1`. Unknown event types go to the DLQ (`TopicNames.OutboxDlq.For(TopicNames.Ref.Seasons)`).

`OutboxPollingPublisher` is a `BackgroundService` with configurable polling interval and batch size (bound from `OutboxPolling` config section; defaults: 5 s / 100 messages).

---

## Presentation

### gRPC services

```
SeasonCommandGrpcService  (SeasonCommandService.SeasonCommandServiceBase)
  CreateSeason, AddTeamToSeason, RemoveTeamFromSeason,
  ScheduleGame, RescheduleGame, CancelGame, PostponeGame

SeasonQueryGrpcService    (SeasonQueryService.SeasonQueryServiceBase)
  GetSeason, GetSeasonSchedule, GetTeamSeason, GetTeamSchedule,
  GetScheduledGame, GetGamesOnDate, GetMostRecentSeason
```

Each method: validates proto request via FluentValidation → translates to command/query → dispatches → translates `ErrorOr<T>` to proto response or `RpcException`.

### Validators

Registered as singletons in `Presentation/DependencyInjection.cs`.

| Request | Key rules |
|---|---|
| `CreateSeasonRequest` | `LeagueId` non-empty valid GUID. `Year` in `[MinYear, currentYear + 5]`. |
| `AddTeamToSeasonRequest` | All GUIDs non-empty. `Year > 0`. |
| `RemoveTeamFromSeasonRequest` | All GUIDs non-empty. `Year > 0`. |
| `ScheduleGameRequest` | All GUIDs non-empty. `HomeTeamId ≠ AwayTeamId`. `GameType ≠ Unspecified`. `ScheduledAt` non-null. |
| `RescheduleGameRequest` | `ScheduledGameId` non-empty valid GUID. `NewScheduledAt` non-null. |
| `CancelGameRequest` | `ScheduledGameId` non-empty valid GUID. |
| `PostponeGameRequest` | `ScheduledGameId` non-empty valid GUID. |
| `GetSeasonRequest` | `LeagueId` non-empty valid GUID. `Year > 0`. |
| `GetSeasonScheduleRequest` | `LeagueId` valid GUID. `Year > 0`. `GameTypeFilter` must be a defined enum value. |
| `GetTeamSeasonRequest` | All GUIDs non-empty. `Year > 0`. |
| `GetTeamScheduleRequest` | All GUIDs non-empty. `Year > 0`. `GameTypeFilter` valid enum. |
| `GetScheduledGameRequest` | `ScheduledGameId` non-empty valid GUID. |
| `GetGamesOnDateRequest` | `LeagueId` valid GUID. `Year > 0`. `Date` non-null with valid calendar components. |
| `GetMostRecentSeasonRequest` | `LeagueId` non-empty valid GUID. |

### Interceptors

- `ExceptionMappingInterceptor`: maps `DomainException`, `ArgumentException`, `FormatException` → `StatusCode.InvalidArgument`; all others → `StatusCode.Internal`; `RpcException` passes through.

<!-- CONFLICT: CLAUDE.md documented SeasonTranslator, TeamSeasonTranslator, ScheduledGameTranslator as concrete translator classes, but only the ITranslator<TSource, TTarget> interface abstraction exists in code. Query handlers appear to do inline translation. Resolve: confirm inline translation is intentional and remove the translator class docs, or implement the classes. -->

---

## Cross-service gRPC call strategy

gRPC clients registered in `Infrastructure/DependencyInjection.cs` via `AddGrpcClient<T>()`. Addresses read from `appsettings.json` under `ServiceEndpoints:League`, `ServiceEndpoints:Team`, `ServiceEndpoints:Stadium`.

| Command | Calls |
|---|---|
| `CreateSeason` | `LeagueService.GetLeagueById` |
| `AddTeamToSeason` | `LeagueService.GetDivisionById`, `TeamService.GetTeamById` |
| `ScheduleGame` | `StadiumService.WasStadiumActiveOn` |
| `RescheduleGame` | `StadiumService.WasStadiumActiveOn` |

**Error translation** (`RpcExceptionExtensions.ToError()`):
- `StatusCode.NotFound` → `Error.NotFound`
- `StatusCode.AlreadyExists` → `Error.Conflict`
- `StatusCode.InvalidArgument` → `Error.Validation`
- `StatusCode.Unavailable` / `StatusCode.DeadlineExceeded` → `Error.Failure` (transient; let caller retry)
- Default → `Error.Failure`

---

## Design Notes

### Two aggregate roots

The root CLAUDE.md spec models `TeamSeason` and `ScheduledGame` as child entities of a single `Season` aggregate root. This service splits into two aggregate roots instead.

**Season** owns `TeamSeason` child entities (max ~35 per season). Team-alignment operations never need the game list. **ScheduledGame** is a standalone root: MLB alone produces ~2,430 regular season games plus spring training and postseason — loading them all as children on every team-alignment query is unacceptable. `RescheduleGame` and `CancelGame` target a single game by `ScheduledGameId`; if games were children, every such mutation would load the entire schedule unnecessarily.

**Cross-aggregate invariant enforcement:** The invariant *"both teams must be participants in the season before a game can be scheduled"* is enforced in the `ScheduleGame` command handler via `DoesSeasonContainTeamQuery`, not in domain logic. Standard DDD practice for cross-aggregate invariants.

### Static factory methods

The root CLAUDE.md documents a nested `Builder` class as the standard construction pattern. This service uses static factory methods instead (`Season.Create`, `Season.Rehydrate`, `ScheduledGame.Schedule`, `ScheduledGame.Rehydrate`). Both aggregates have a small, fixed set of required fields with no optional parameters — the Builder's ceremony adds no clarity here. Future aggregates in this service should prefer factory methods unless genuinely optional/conditional fields benefit from a builder.

### Composite SeasonId in EF

EF Core does not natively support owned-type composite keys as navigation targets. `SeasonRepository.GetPersistenceModelAsync` filters manually on both `LeagueId` and `Year` columns. The factory lambda pre-populates both columns so EF can attach the persistence model correctly.

### Schedule query performance

`GetSeasonSchedule`, `GetTeamSchedule`, `GetGamesOnDate`, and `AnyGamesForTeamInSeasonQuery` must **never** load the `Season` aggregate — they query `scheduled_games` directly via `ISeasonDbQueryContext` (`AsNoTracking`). The five declared indexes on `scheduled_games` cover all hot query paths.

### Postponed game semantics

`MarkPostponed()` is a valid status transition. Whether a postponed game is later rescheduled in place (updating `ScheduledAt`) or cancelled and replaced with a new `ScheduledGame` (new ID) is deferred. For now, treat postpone as "no known makeup date yet" — it can subsequently be rescheduled via `RescheduleGame`.

### Other deferred decisions

- **`ScheduledAt` time zone:** Stored as `DateTimeOffset` (UTC). Stadium local time is not stored here — downstream services convert using the stadium's location from StadiumService.
- **Bulk scheduling:** A `BulkScheduleGames` command may be needed for historical ingestion. Deferred pending `GameDataService` bulk-ingestion patterns.
- **Game uniqueness constraint:** Whether `(home_team_id, away_team_id, scheduled_at)` should be unique (doubleheaders break naive uniqueness) is deferred. Ingestion pipeline deduplication is the current strategy.
