# Season Service — Design Specification

## Purpose

The Season Service is the integration hub of Phase 1. It binds together teams, leagues, stadiums, and
game schedules into the season-level view that downstream prediction, odds, and data-ingestion services
depend on. It holds no reference data of its own — every meaningful entity it references (league,
team, division, stadium) lives in a sibling service. Its value is in asserting the relationships
between those entities for a given year and making those relationships efficiently queryable.

---

## Aggregate Boundaries — Key Design Decision

The root CLAUDE.md spec models `TeamSeason` and `ScheduledGame` as child entities of a single
`Season` aggregate root. After considering query and mutation patterns, **this service departs from
that model** by splitting into **two aggregate roots**:

| Aggregate | Owns | Identity |
|---|---|---|
| `Season` | `TeamSeason` child entities | Composite `SeasonId(LeagueId, Year)` |
| `ScheduledGame` | Scalar state (status, reschedule history) | `ScheduledGameId(Guid)` |

**Rationale:**

- **Scale.** MLB alone produces ~2,430 regular season games plus spring training and postseason. Loading
  all 3,000+ `ScheduledGame` entities as children every time a team alignment query arrives is
  unacceptable. The Season aggregate's team-alignment operations (`AddTeam`, `RemoveTeam`) never
  need the game list — they only need the 30-entry `TeamSeasons` collection.

- **Mutation granularity.** `RescheduleGame` and `CancelGame` target a single game by
  `ScheduledGameId`. If games are child entities of `Season`, every such mutation must load the
  entire schedule to find the one game — even though no other game is touched.

- **Independent lifecycle.** A `ScheduledGame` can be queried, rescheduled, or cancelled entirely
  independently of the season's team-alignment state. These are orthogonal concerns.

**Cross-aggregate invariant enforcement:** The invariant *"both teams must be participants in the
season before a game can be scheduled"* is enforced by the `ScheduleGame` command handler at the
application layer: it loads the `Season` aggregate, calls `season.ContainsTeam(homeTeamId)` and
`season.ContainsTeam(awayTeamId)`, and returns `Error.Validation` if either check fails. This is
standard DDD practice for cross-aggregate invariants.

---

## Aggregate Construction — Key Design Decision

The root `CLAUDE.md` documents a **nested `Builder` class** with fluent setters and a private
constructor as the standard aggregate construction pattern (used in `PlayerService`). This service
intentionally departs from that pattern in favour of **static factory methods**:

| Aggregate | Construction methods |
|---|---|
| `Season` | `Season.Create(leagueId, year)` · `Season.Rehydrate(id, teamSeasons)` |
| `ScheduledGame` | `ScheduledGame.Schedule(...)` · `ScheduledGame.Rehydrate(...)` |

**Rationale:** Both aggregates have a small, fixed set of required fields with no optional
parameters and no complex conditional assembly — the Builder's step-by-step fluency adds ceremony
without clarity here. Static factory methods are more idiomatic for these shapes and keep
construction paths explicit and discoverable. Future contributors should prefer factory methods for
new aggregates in this service unless the aggregate has genuinely optional or conditionally required
fields that benefit from a builder.

---

## Domain Layer

### Value Objects

```
SeasonId                  record struct (LeagueId LeagueId, int Year)
ScheduledGameId           record struct (Guid Value) — New() / From(Guid)
TeamSeasonId              record struct (TeamId TeamId, SeasonId SeasonId)
```

`SeasonId` is composite — there is no standalone GUID. It persists as a `(league_id UUID, year INT)`
compound PK. `ScheduledGameId` is a standard single-GUID value object (same pattern as `PlayerId`,
`StadiumId`, etc.).

`LeagueId`, `TeamId`, `DivisionId`, `ConferenceId`, and `StadiumId` are **foreign references** —
this service stores their raw `Guid` values but does not own the named entities. Validate their
existence at write time via gRPC; never join across service boundaries.

### Enums

```
GameType:     SpringTraining | RegularSeason | WildCard | DivisionSeries
              | ChampionshipSeries | WorldSeries | AllStar

GameStatus:   Scheduled | Postponed | Cancelled
```

`GameStatus` is owned by `ScheduledGame`; it is the only mutable field after creation other than
`ScheduledAt`.

### Season Aggregate

```
Season  (AggregateRoot<SeasonId>)
├── SeasonId          composite (LeagueId, Year)
├── LeagueId          reference (foreign Guid)
├── Year              int
└── TeamSeasons       List<TeamSeason>  — child entities; max ~35 entries
```

**Domain methods:**

| Method | Invariants |
|---|---|
| `Season.Create(leagueId, year)` | `year >= 1800`. Raises `SeasonCreated`. |
| `Season.Rehydrate(id, teamSeasons)` | Rebuilds from persistence. No events raised. |
| `AddTeam(teamId, divisionId, conferenceId)` | Team not already in season. Raises `TeamAddedToSeason`. |
| `RemoveTeam(teamId)` | Team must be present. **Does not** block on scheduled games — that guard lives in the command handler. Raises `TeamRemovedFromSeason`. |
| `ContainsTeam(teamId) → bool` | Read-only; used by `ScheduleGame` handler. |
| `FindTeamSeason(teamId) → TeamSeason?` | Read-only. |

### TeamSeason Child Entity

```
TeamSeason  (Entity<TeamSeasonId>)
├── TeamSeasonId      composite (TeamId, SeasonId)
├── TeamId            reference
├── SeasonId          back-reference
├── DivisionId        reference
└── ConferenceId      reference  (stored for query convenience, derived from DivisionId)
```

`TeamSeason` has no independent lifecycle — it exists only within a `Season` aggregate. Mutating
its `DivisionId`/`ConferenceId` after insertion is not currently supported (drop and re-add
instead, while in pre-production).

### ScheduledGame Aggregate

```
ScheduledGame  (AggregateRoot<ScheduledGameId>)
├── ScheduledGameId   Guid
├── SeasonId          foreign reference  (league_id + year)
├── HomeTeamId        reference
├── AwayTeamId        reference
├── StadiumId         reference
├── ScheduledAt       DateTimeOffset
├── GameType          GameType enum
└── Status            GameStatus enum  (default: Scheduled)
```

**Domain methods:**

| Method | Invariants |
|---|---|
| `ScheduledGame.Schedule(seasonId, homeTeamId, awayTeamId, stadiumId, scheduledAt, gameType)` | `homeTeamId ≠ awayTeamId`. Raises `GameScheduled`. |
| `ScheduledGame.Rehydrate(...)` | Rebuilds from persistence. No events. |
| `Reschedule(newScheduledAt)` | Game must not be `Cancelled`. Raises `GameRescheduled`. |
| `Cancel()` | Game must not already be `Cancelled`. Raises `GameCancelled`. |
| `MarkPostponed()` | Game must be `Scheduled`. Raises `GamePostponed`. |

The aggregate does **not** validate team/stadium existence — those checks happen at the command
handler via cross-service gRPC calls before the aggregate factory is invoked.

### Domain Events

All events raised by both aggregates are published to topic `ref.baseball.seasons`.
Partition key: `SeasonId` (serialized as `"{league_id}:{year}"` for string-keyed Kafka topics).

| Event | Aggregate | Discriminator |
|---|---|---|
| `SeasonCreated` | `Season` | `season.created` |
| `TeamAddedToSeason` | `Season` | `season.team-added` |
| `TeamRemovedFromSeason` | `Season` | `season.team-removed` |
| `GameScheduled` | `ScheduledGame` | `season.game-scheduled` |
| `GameRescheduled` | `ScheduledGame` | `season.game-rescheduled` |
| `GameCancelled` | `ScheduledGame` | `season.game-cancelled` |
| `GamePostponed` | `ScheduledGame` | `season.game-postponed` |

`GameScheduled` is the most important integration event. Downstream services (Game Data Service,
Prediction Service) subscribe to it to know a game slot exists before live data arrives. Its payload
must include: `ScheduledGameId`, `SeasonId`, `HomeTeamId`, `AwayTeamId`, `StadiumId`,
`ScheduledAt`, `GameType`.

---

## Application Layer

### Repository Abstractions

```csharp
// In Application/Abstractions/Repositories/

public interface ISeasonRepository : IRepository<Season, SeasonId>
{
    Task<ErrorOr<Season>> GetByIdAsync(SeasonId id, CancellationToken ct = default);
    Task<ErrorOr<bool>> ExistsAsync(SeasonId id, CancellationToken ct = default);
    Task<ErrorOr<Success>> AddAsync(Season season, CancellationToken ct = default);
}

public interface IScheduledGameRepository : IRepository<ScheduledGame, ScheduledGameId>
{
    Task<ErrorOr<ScheduledGame>> GetByIdAsync(ScheduledGameId id, CancellationToken ct = default);
    Task<ErrorOr<bool>> AnyGamesForTeamInSeasonAsync(TeamId teamId, SeasonId seasonId, CancellationToken ct = default);
    Task<ErrorOr<Success>> AddAsync(ScheduledGame game, CancellationToken ct = default);
}
```

`AnyGamesForTeamInSeasonAsync` is used by the `RemoveTeamFromSeason` command handler to guard
against orphaning scheduled games (returns `Error.Conflict` if any games remain for that team).

### Commands

One folder per use case under `Application/Season/<UseCase>/` and
`Application/ScheduledGame/<UseCase>/`.

| Command | Handler Notes |
|---|---|
| `CreateSeasonCommand(LeagueId, Year)` | Call `LeagueService.GetLeagueById` first. If league not found → `Error.NotFound`. If season already exists → `Error.Conflict`. Raises `SeasonCreated`. |
| `AddTeamToSeasonCommand(LeagueId, Year, TeamId, DivisionId)` | Load `Season`. Call `LeagueService.GetDivisionById(divisionId)` to verify division belongs to this league and derive `ConferenceId`. Call `TeamService.GetTeamById(teamId)` to verify team exists. Add to aggregate. |
| `RemoveTeamFromSeasonCommand(LeagueId, Year, TeamId)` | Load `Season`. Call `_scheduledGameRepo.AnyGamesForTeamInSeasonAsync()` — reject with `Error.Conflict` if any games exist. Then `season.RemoveTeam(teamId)`. |
| `ScheduleGameCommand(LeagueId, Year, HomeTeamId, AwayTeamId, StadiumId, ScheduledAt, GameType)` | Load `Season`. Check both teams via `season.ContainsTeam()`. Call `StadiumService.WasStadiumActiveOn(stadiumId, scheduledAt.Date)`. Create `ScheduledGame.Schedule(...)`. |
| `RescheduleGameCommand(ScheduledGameId, DateTimeOffset NewScheduledAt)` | Load `ScheduledGame`. Call `StadiumService.WasStadiumActiveOn()` for the new date. Call `game.Reschedule(newScheduledAt)`. |
| `CancelGameCommand(ScheduledGameId)` | Load `ScheduledGame`. Call `game.Cancel()`. |
| `PostponeGameCommand(ScheduledGameId)` | Load `ScheduledGame`. Call `game.MarkPostponed()`. |

All cross-service gRPC calls use the generated clients from `Baseball.Contracts`. If the sibling
service returns a non-OK status, translate to `Error.Validation` (for data errors) or
`Error.Failure` (for transient errors). Do not retry inline — let the caller retry.

### Queries

Queries are split between Application (internal / infrastructure-resolved) and Presentation
(gRPC-request-shaped). Infrastructure-layer query handlers have direct EF access via
`ISeasonDbQueryContext` (read-only, `AsNoTracking`).

| Query | Notes |
|---|---|
| `GetSeasonQuery(LeagueId, Year)` | Returns season metadata + full `TeamSeason` list (no game list). Lightweight. |
| `GetSeasonScheduleQuery(LeagueId, Year, GameType?)` | Returns all `ScheduledGame` records for a season, optionally filtered by type. Bypasses the Season aggregate — queries `scheduled_games` table directly via `ISeasonDbQueryContext`. |
| `GetTeamSeasonQuery(TeamId, LeagueId, Year)` | Returns team's division/conference assignment + full game slate (home and away). |
| `GetTeamScheduleQuery(TeamId, LeagueId, Year, GameType?)` | Returns games for a single team (home + away), optionally filtered by type. |
| `GetScheduledGameQuery(ScheduledGameId)` | Single game lookup. |
| `GetGamesOnDateQuery(LeagueId, Year, DateOnly)` | Returns all games for a league-season scheduled on the given date. Uses a date-cast index on `scheduled_at`. |
| `GetMostRecentSeasonQuery(LeagueId)` | Returns the highest `year` in `seasons` where `league_id = :leagueId` and at least one game exists. |

Schedule queries (`GetSeasonScheduleQuery`, `GetTeamScheduleQuery`, `GetGamesOnDateQuery`) must
**never** load the `Season` aggregate — they query `scheduled_games` directly for performance.
Keep them in `Infrastructure/Queries/` with direct `DbContext` access, same pattern as
`PlayerAliasFuzzyQuery`.

---

## Infrastructure Layer

### Persistence Models

```
SeasonPersistenceModel
├── LeagueId     Guid   — part of compound PK
├── Year         int    — part of compound PK
└── TeamSeasons  List<TeamSeasonPersistenceModel>

TeamSeasonPersistenceModel
├── TeamId       Guid   — part of compound PK (with league_id + year)
├── LeagueId     Guid
├── Year         int
├── DivisionId   Guid
└── ConferenceId Guid

ScheduledGamePersistenceModel
├── Id           Guid   — PK
├── LeagueId     Guid   — FK composite part (with Year → seasons table)
├── Year         int    — FK composite part
├── HomeTeamId   Guid
├── AwayTeamId   Guid
├── StadiumId    Guid
├── ScheduledAt  DateTimeOffset
├── GameType     int    — stored as int enum
└── Status       int    — stored as int enum
```

### EF Configurations and Indexes

**`SeasonConfiguration`:**
- Compound PK: `(league_id, year)`
- Has-many `TeamSeasons` (owned navigation, cascade delete)

**`TeamSeasonConfiguration`:**
- Compound PK: `(team_id, league_id, year)`
- FK back to `seasons(league_id, year)`

**`ScheduledGameConfiguration`:**

```sql
-- Required for GetGamesOnDate (very hot path)
CREATE INDEX ix_scheduled_games_date
    ON scheduled_games (league_id, year, (scheduled_at::date));

-- Required for GetTeamSchedule (home games)
CREATE INDEX ix_scheduled_games_home_team
    ON scheduled_games (home_team_id, league_id, year);

-- Required for GetTeamSchedule (away games)
CREATE INDEX ix_scheduled_games_away_team
    ON scheduled_games (away_team_id, league_id, year);

-- Required for AnyGamesForTeamInSeasonAsync (covers both home and away via two queries)
-- Above two indexes already cover this.

-- Required for stadium audits / future park factor queries
CREATE INDEX ix_scheduled_games_stadium
    ON scheduled_games (stadium_id);

-- Required for GetSeasonSchedule (the primary fan-out query)
CREATE INDEX ix_scheduled_games_season
    ON scheduled_games (league_id, year, game_type, status);
```

Declare all non-PK indexes in EF `OnModelCreating` via `HasIndex(...)`.

### DbContext and Abstractions

```
ISeasonDbContext    — write interface; used by repositories and UnitOfWork
ISeasonDbQueryContext — read-only interface; used by query handlers (AsNoTracking)
SeasonDbContext     — EF Core DbContext implementing both interfaces
```

Follow the same `IPlayerDbContext` / `IPlayerDbQueryContext` dual-interface pattern from
PlayerService. Query handlers in `Infrastructure/Queries/` take `ISeasonDbQueryContext` as a
constructor dependency so they can never pollute the change tracker.

### Two Repositories, One Unit of Work

```
SeasonRepository     : SynchronizedRepository<Season, SeasonId, SeasonPersistenceModel>
                       also implements ISeasonRepository (for extra methods)

ScheduledGameRepository : SynchronizedRepository<ScheduledGame, ScheduledGameId, ScheduledGamePersistenceModel>
                          also implements IScheduledGameRepository

SeasonUnitOfWork     : IUnitOfWork  — synchronizes both repos, then SaveChanges
```

Both repositories register as `IPersistenceSynchronizer` so the unit of work can flush both before
the single `SaveChangesAsync` call. This ensures atomicity when a command touches both aggregates
in one request (currently none do, but the pattern supports it).

### Composite SeasonId Mapping in EF

EF Core does not natively support owned-type composite keys as navigations. Use an explicit owned
entity type for `SeasonId` backed by two columns (`league_id`, `year`). In the
`SynchronizedRepository<Season, SeasonId, SeasonPersistenceModel>`, the
`GetPersistenceModelAsync` override filters on both columns:

```csharp
protected override async Task<ErrorOr<SeasonPersistenceModel>> GetPersistenceModelAsync(
    SeasonId id, CancellationToken ct)
{
    var model = await _context.Seasons
        .Include(s => s.TeamSeasons)
        .FirstOrDefaultAsync(s =>
            s.LeagueId == id.LeagueId.Value && s.Year == id.Year, ct);

    return model is null
        ? Error.NotFound("Season.NotFound", $"Season ({id.LeagueId},{id.Year}) not found.")
        : model;
}
```

The `_createPersistenceModelInstance(id)` lambda passed to the base class creates an empty
`SeasonPersistenceModel` pre-populated with `league_id` and `year` (needed so EF can attach it).

---

## Presentation Layer

### gRPC Services

Two services, same pattern as `PlayerCommandGrpcService` / `PlayerQueryGrpcService`:

```
SeasonCommandGrpcService  — handles CreateSeason, AddTeamToSeason, RemoveTeamFromSeason,
                            ScheduleGame, RescheduleGame, CancelGame, PostponeGame
SeasonQueryGrpcService    — handles all read RPCs
```

Each gRPC method:
1. Validates the proto request via a `FluentValidation` validator (registered as singleton).
2. Translates proto → command/query.
3. Dispatches to the handler.
4. Translates `ErrorOr<T>` result → proto response or `RpcException` (via `ExceptionMappingInterceptor`).

Proto contracts live in `Baseball.Contracts` — do not define message types here.

### Validators (FluentValidation)

One validator per request type, registered in `Presentation/DependencyInjection.cs`. Key rules:

| Request | Validation Rules |
|---|---|
| `CreateSeasonRequest` | `Year` in `[1800, currentYear + 5]` (allow near-future seasons). `LeagueId` is a valid non-empty GUID. |
| `AddTeamToSeasonRequest` | All GUIDs non-empty. |
| `ScheduleGameRequest` | `HomeTeamId ≠ AwayTeamId`. `GameType` is a known enum value. |
| `RescheduleGameRequest` | `NewScheduledAt` is a valid timestamp. |

### Translators

```
SeasonTranslator          — Season aggregate → GetSeasonResponse proto
TeamSeasonTranslator      — TeamSeason entity → TeamSeasonProto
ScheduledGameTranslator   — ScheduledGame aggregate → ScheduledGameProto
```

---

## Cross-Service gRPC Call Strategy

SeasonService calls three sibling services. Inject their generated gRPC clients via DI. Register
them in `Infrastructure/DependencyInjection.cs` using `AddGrpcClient<T>()`.

| Command | Calls |
|---|---|
| `CreateSeason` | `LeagueService.GetLeagueById` |
| `AddTeamToSeason` | `LeagueService.GetDivisionById`, `TeamService.GetTeamById` |
| `ScheduleGame` | `StadiumService.WasStadiumActiveOn` |
| `RescheduleGame` | `StadiumService.WasStadiumActiveOn` |

**Error translation:**
- `StatusCode.NotFound` from sibling → `Error.NotFound(...)` → `Error.Validation` surfaced to caller (the referenced entity doesn't exist)
- `StatusCode.Unavailable` / `StatusCode.DeadlineExceeded` → `Error.Failure` (transient; let the caller retry)

**Configuration:** Service addresses are in `appsettings.json` under `ServiceEndpoints:League`,
`ServiceEndpoints:Team`, `ServiceEndpoints:Stadium`. Use environment-variable overrides for
docker-compose / k8s.

---

## Program.cs

```csharp
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddApplication();
builder.Services.AddPresentation();

// Apply migrations on startup
using var scope = app.Services.CreateScope();
var db = scope.ServiceProvider.GetRequiredService<SeasonDbContext>();
await db.Database.MigrateAsync();
```

No auth interceptor (reads are open; write auth deferred to a later phase). Single
`ExceptionMappingInterceptor` in the gRPC pipeline.

---

## EF Core Migration Notes

Initial migration must:
1. Create `seasons` table with `(league_id, year)` compound PK.
2. Create `team_seasons` table with `(team_id, league_id, year)` compound PK and FK to `seasons`.
3. Create `scheduled_games` table with `id` UUID PK and FK to `seasons(league_id, year)`.
4. Create all indexes listed under "EF Configurations and Indexes" above.
5. Create `outbox_messages` table (same schema as other services).

Run migrations from the `SeasonService` project root:
```
dotnet ef migrations add InitialSchema --project SeasonService
dotnet ef database update --project SeasonService
```

---

## Open Questions / Deferred Decisions

- **Postponed vs Cancelled**: `MarkPostponed()` is modeled as a status transition. Whether a
  postponed game later becomes a new `ScheduledGame` (with a new ID) or is rescheduled in place
  is deferred. For now, treat `Postpone` the same as `Reschedule` pending rescheduled date, or
  leave it as a terminal status that signals "no known makeup date yet".

- **`ScheduledAt` time zone**: Store as `DateTimeOffset` (UTC). The stadium's local time zone is not
  stored here — presentation layer or downstream services convert to local time using the stadium's
  location from StadiumService.

- **Bulk scheduling**: Adding 2,430 regular season games one-at-a-time via `ScheduleGame` is
  feasible but slow. A `BulkScheduleGames` command (batch of games in one request) is likely needed
  for historical data ingestion. Defer design until `GameDataService` bulk-ingestion patterns are clearer.

- **Game uniqueness constraint**: Should `(home_team_id, away_team_id, scheduled_at)` be unique?
  Doubleheaders break this (same teams, same day, different time). Use a narrower constraint:
  `(home_team_id, away_team_id, scheduled_at)` with a partial index excluding `Cancelled` games,
  or omit the constraint entirely and rely on ingestion pipeline deduplication. Decision deferred.
