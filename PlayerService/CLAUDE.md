# CLAUDE.md — Player Service

The golden source of truth for baseball player reference data. Read-heavy reference service — stores player identity, biographical attributes that are stable over a career, and the alias / external-ID surface that downstream services use to canonicalize feed data to our internal `PlayerId`.

Out of scope: rosters, team affiliation history, in-game stats, weight/physical-conditioning time series, salary, contract data.

---

## Architecture

**Clean Architecture + DDD + CQRS**, per the repo-wide conventions in the root `CLAUDE.md`. Dependency rule: Presentation → Application → Domain (zero framework refs). Infrastructure depends on Application abstractions only.

**Tech stack:** .NET 10, gRPC (`Grpc.AspNetCore`) + JSON transcoding (`Microsoft.AspNetCore.Grpc.JsonTranscoding`), PostgreSQL via EF Core 10 (Npgsql), `ErrorOr`, `FluentValidation`, Serilog. In-house CQRS dispatcher (no MediatR). Outbox → Kafka via `OutboxPollingPublisher`.

**No auth, no multi-tenancy.** Single-tenant repo; all data is global baseball reference. Interceptor chain is `ExceptionMappingInterceptor` only.

**Ports:**

| Endpoint | URL | Protocol |
|---|---|---|
| gRPC | `http://localhost:5200` | HTTP/2 |
| REST / JSON transcoding | `http://localhost:5201` | HTTP/1.1 |

See root CLAUDE.md → *Kestrel endpoint configuration* for the dual-endpoint rationale.

---

## Domain Model

### Aggregate: `Player` (root)

```
Player (AggregateRoot<PlayerId>)
├── FullName             (ValueObject: First, Middle?, Last, Suffix?)
├── DateOfBirth          (required)
├── BirthCity            (ValueObject: City, Region?, Country) — stable for life
├── HeightInches         (nullable; stable once set)
├── BattingHandedness    (enum: Left, Right, Switch)
├── ThrowingHandedness   (enum: Left, Right)
├── DebutDate            (nullable)
├── CurrentStatus        (derived from latest StatusHistory entry)
├── StatusHistory        (collection of PlayerStatusPeriod child entities)
├── Aliases              (collection of PlayerAlias child entities)
└── ExternalIds          (collection of PlayerExternalId value objects)
```

**Why no weight:** weight changes meaningfully across a career and is better modeled as a time series in a separate service. `Player` only carries attributes that are effectively constant over a player's active life (DOB, birth city, height, handedness).

### Child entity: `PlayerStatusPeriod`

```
PlayerStatusPeriod (Entity<PlayerStatusPeriodId>)
├── Status      (PlayerStatus enum)
├── EffectiveFrom  (DateOnly, required)
└── EffectiveTo    (DateOnly?, null = current)
```

**`PlayerStatus` enum:** `Active`, `Inactive`, `Retired`, `Deceased`.

Status is **temporal** — every change is recorded as a new period. This lets us answer "was this player Active on date X?" by finding the period whose `[EffectiveFrom, EffectiveTo)` contains X. The aggregate maintains the invariant that periods are contiguous, non-overlapping, and ordered, and that exactly one period has `EffectiveTo == null` (the current state).

### Child entity: `PlayerAlias`

```
PlayerAlias (Entity<PlayerAliasId>)
├── Value           (string, original form — preserves casing, accents, native script)
├── NormalizedValue (string, lowercased/accent-stripped — used for fuzzy matching and uniqueness)
├── Source          (string?, e.g. "mlb-stats-api", "retrosheet", "manual")
└── IsPrimary       (bool)
```

- Aliases are first-class but **not** the primary lookup mechanism for downstream services — most services map `(Source, ExternalId) → PlayerId` once at ingest and then operate on `PlayerId`. Aliases exist primarily to feed `ResolvePlayerByName` and to record known alternate spellings / native-script names.
- Invariant: exactly one alias has `IsPrimary = true`. The primary alias is auto-maintained to match `FullName` whenever the name changes; it cannot be removed directly (must be replaced by promoting another alias or renaming the player).
- `Value` is stored normalized (lowercased, accent-stripped) for fuzzy matching; the original form is preserved alongside.
- `Source` is optional and informational — it records who told us about this alias. It is not part of the alias's identity; uniqueness is on `(PlayerId, NormalizedValue)`.

### Value object: `PlayerExternalId`

```
PlayerExternalId (ValueObject)
├── Source      (PlayerExternalIdSource enum)
└── Value       (string)
```

**`PlayerExternalIdSource` enum (v1):** `MlbStatsApi`, `Retrosheet`.

- Modeled as a collection-of-value-objects on the aggregate so adding a new source later (FanGraphs, Baseball-Reference, etc.) is a single enum + handler addition.
- Uniqueness: `(Source, Value)` is globally unique across all players. Enforced by a unique index on the persistence side and by an Application-layer conflict check on assignment.
- Identity resolution queries are keyed off this collection.

### Value object: `PlayerId`

Standalone GUID. Minted via `PlayerId.New()`, rehydrated via `PlayerId.FromGuid(Guid)`. Player has no composite identity.

---

## Identity Resolution (primary use case)

Most other services in this repo will hold a `PlayerId` and ask us for shape data, **not** the other way around. The "name/alias → PlayerId" path is a one-time bootstrap that happens at ingest. Therefore the read surface is biased toward `ById` queries; alias and external-ID queries exist but are expected to be lower-volume.

**Lookup precedence (recommended for ingestion pipelines):**
1. `GetPlayerByExternalId(source, value)` — deterministic, preferred when an external ID is on the feed.
2. `ResolvePlayerByName(name, dobHint?)` — fuzzy, returns scored candidates. Only used when no external ID is available.
3. Fall back to manual review / `RegisterPlayer`.

---

## Use Cases

### Commands

| Command | Notes |
|---|---|
| `RegisterPlayer` | name, DOB, handedness, birth city, optional height/debut, optional initial external IDs. Auto-creates the primary alias from `FullName`. Raises `PlayerRegistered` and an initial `PlayerStatusPeriod(Active, today)`. |
| `UpdatePlayerCoreAttributes` | name, height, debut date, birth city corrections. Renaming auto-updates the primary alias. `BattingHandedness` and `ThrowingHandedness` are immutable after registration — they are not updatable via this command. |
| `AssignPlayerExternalId` | `(source, value)`. Conflict if `(source, value)` already exists on another player. |
| `RemovePlayerExternalId` | `(source)`. |
| `AddPlayerAlias` | `(value, source?)`. Normalizes; conflict if `(player, normalized value)` already exists. |
| `RemovePlayerAlias` | by `PlayerAliasId`. Cannot remove primary. |
| `PromotePlayerAliasToPrimary` | flips `IsPrimary` and demotes the previous primary. |
| `ChangePlayerStatus` | `(newStatus, effectiveFrom)`. Closes the current open period at `effectiveFrom` and opens a new one. Validates that `effectiveFrom` is not before the current period's start and is not in the future. |

### Queries

| Query | Notes |
|---|---|
| `GetPlayerById(PlayerId)` | Canonical shape lookup. **Primary read path.** |
| `GetPlayersByIds(IEnumerable<PlayerId>)` | Batch lookup for downstream services hydrating many players at once. |
| `GetPlayerByExternalId(source, value)` | Identity resolution by deterministic external ID. |
| `ResolvePlayerByName(name, dobHint?, limit)` | Fuzzy name resolution. Returns scored candidates `(PlayerId, score, matchedAlias)`. See below. |
| `WasPlayerActiveOn(PlayerId, DateOnly)` | Answers the temporal status question by walking `StatusHistory`. Returns `bool` + the matching period's status. |
| `GetPlayerStatusHistory(PlayerId)` | Full timeline. |

### Fuzzy name resolution

`ResolvePlayerByName` should support light fuzziness without becoming a search engine:

- Normalize input (lowercase, strip accents/punctuation, collapse whitespace).
- Match against the normalized `Value` column on `PlayerAlias` using PostgreSQL **`pg_trgm`** similarity (`%` operator + `similarity()` for scoring). Index: `GIN (normalized_value gin_trgm_ops)`.
- Optional `dobHint` (year or full date) is used as a filter/boost to disambiguate common names.
- Return top-N candidates with similarity score; caller decides the threshold. The service does not auto-pick a winner.
- If we outgrow `pg_trgm` (e.g. need phonetic / native-script matching), revisit Elasticsearch — but **start with `pg_trgm`**, same posture as `FinancialInstrumentService` deferred full-text decision.

---

## Domain Events (outbox discriminators — never change)

| Event | Discriminator |
|---|---|
| `PlayerRegistered` | `player.registered` |
| `PlayerCoreAttributesUpdated` | `player.core-updated` |
| `PlayerExternalIdAssigned` | `player.external-id-assigned` |
| `PlayerExternalIdRemoved` | `player.external-id-removed` |
| `PlayerAliasAdded` | `player.alias-added` |
| `PlayerAliasRemoved` | `player.alias-removed` |
| `PlayerAliasPromoted` | `player.alias-promoted` |
| `PlayerStatusChanged` | `player.status-changed` |

**Outbox topic:** `ref.baseball.players`. Partition key: `PlayerId`.

**Known v1 limitation — `PlayerRegistered` payload omits the initial status period.** The event carries the player's identity, biographical attributes, and `InitialExternalIds`, but not the `effectiveFrom` of the initial Active period. Consumers that need to project status history off events alone cannot reconstruct the initial period from `PlayerRegistered` and must additionally consume `PlayerStatusChanged` (or query the read side). Acceptable for v1; revisit if a downstream consumer needs event-only history.

---

## Invariants

- `DateOfBirth` is required and must be in the past.
- `DebutDate`, when set, must be on or after `DateOfBirth`.
- Exactly one `PlayerAlias` has `IsPrimary = true` at all times after registration.
- The primary alias's normalized value must equal the normalized form of `FullName`. Renaming the player rewrites it.
- `(Source, Value)` on `PlayerExternalId` is globally unique. Enforced by unique index + Application-layer conflict check.
- `(PlayerId, NormalizedAliasValue)` is unique per player.
- `StatusHistory` is non-empty, contiguous, non-overlapping, ordered by `EffectiveFrom`. Exactly one period has `EffectiveTo == null`.
- `ChangePlayerStatus.effectiveFrom` must be `>=` the open period's `EffectiveFrom` and `<=` today (future-dated status changes are rejected).

Invariant violations throw `DomainException`. Expected failures (not found, conflict, validation) flow through `ErrorOr` and never throw.

---

## Persistence Notes

- Persistence models follow the repo-wide `*PersistenceModel` naming convention: `PlayerPersistenceModel`, `PlayerAliasPersistenceModel`, `PlayerStatusPeriodPersistenceModel`, `PlayerExternalIdPersistenceModel`. Hand-written `PlayerMapper` (domain → persistence) and `PlayerRehydrator` (persistence → domain via `Player.Rehydrate()`) live in `Infrastructure/Persistence/Mappers/`.
- **Decision: separate tables, not owned collections.** `PlayerAlias`, `PlayerStatusPeriod`, and `PlayerExternalId` are mapped to their own tables via `IEntityTypeConfiguration` classes in `Infrastructure/Persistence/Configurations/`. This was chosen over EF owned collections to keep the alias trigram index and `(source, value)` uniqueness constraints first-class and queryable, and to allow the `ResolvePlayerByName` raw-SQL path to read from `player_aliases` directly.
- `PlayerDbContext` implements **two abstractions**: `IPlayerDbContext` (write surface used by repositories / unit of work) and `IPlayerDbQueryContext` (read surface that exposes each `DbSet` as `AsNoTracking()` `IQueryable`). Query handlers depend on `IPlayerDbQueryContext` so they cannot accidentally pollute the change tracker. `pg_trgm` is declared via `HasPostgresExtension("pg_trgm")` in `OnModelCreating`.
- Indexes (configured in the EF configurations, will be materialized by the first migration):
  - `players (date_of_birth)` — supports DOB-hinted resolution.
  - `player_external_ids (source, value)` UNIQUE.
  - `player_aliases (player_id, normalized_value)` UNIQUE.
  - `player_aliases (normalized_value) USING GIN (gin_trgm_ops)` — fuzzy resolution.
  - `player_status_periods (player_id, effective_from)`.
- **Initial migration `20260408160944_InitialSchema` has been generated and applied.** It creates all five tables (`players`, `player_aliases`, `player_external_ids`, `player_status_periods`, `outbox_messages`), all standard indexes, and the GIN trigram index via `migrationBuilder.Sql("CREATE INDEX ... USING GIN (normalized_value gin_trgm_ops)")`. The `pg_trgm` extension is activated through the EF model annotation (`HasPostgresExtension("pg_trgm")`) which appears at the top of the migration's `Up` method. Future migrations that touch the alias table must preserve this index.

---

## Outbox

The outbox pipeline is implemented and tested. Notable shape (deviates slightly from the generic repo pattern described in the root `CLAUDE.md`):

- `OutboxMessagePersistenceModel` — table row.
- `IOutboxWriter` / `OutboxWriter` — called by repositories during `SaveChanges` to serialize pulled domain events into outbox rows in the same transaction.
- `IOutboxEventMapper` (one impl: `PlayerOutboxEventMapper` in `Application/Mappers/`) — maps a domain event to its `OutboxEventTypeAttribute` discriminator and JSON payload. Lives in Application so the mapping stays framework-free.
- `IOutboxRouteRegistry` / `PlayerOutboxRouteRegistry` + `IOutboxRoute` / `OutboxRoute` — declarative routing from event discriminator → Kafka topic + partition key extractor.
- `IOutboxMessageDispatcher` / `OutboxMessageDispatcher` — dispatches a single outbox row to its routed destination (currently Kafka; the dispatcher is the seam where the actual broker client is invoked).
- `IOutboxPoller` / `OutboxPoller` — pulls a batch of unprocessed rows, hands them to the dispatcher, marks processed/failed.
- `OutboxPollingPublisher` (`BackgroundService`) + `OutboxPollingOptions` — hosts the poller on an interval. Recent commits added this and unit tests for it.

All outbox routes for this service publish to the topic `ref.baseball.players` keyed by `PlayerId`.

---

## Current Implementation Status

As of this writing the service is largely scaffolded against the design above. Quick map of what exists in the tree:

**Domain (`Domain/`)** — fully implemented.
- `Player` aggregate using static factory methods `Register()` (new player) and `Rehydrate()` (persistence reconstruction), with `PlayerStatusPeriod` and `PlayerAlias` child entities, `PlayerExternalId` / `PlayerId` / `FullName` / `BirthCity` value objects, all enums, all eight domain events with `OutboxEventTypeAttribute` discriminators matching the table above.
- All mutating methods on `Player` (`ChangeStatus`, `UpdateCoreAttributes`, `AssignExternalId`, `RemoveExternalId`, `AddAlias`, `RemoveAlias`, `PromoteAliasToPrimary`) accept a `TimeProvider? timeProvider = null` parameter. When provided, event `OccurredAt` timestamps are sourced from the injected clock; when omitted, `TimeProvider.System` is used. Command handlers always inject the registered `TimeProvider` so timestamps are testable via `FakeTimeProvider`.

**Application (`Application/`)** — all eight commands implemented with handlers (see folders under `Application/Commands/Player/`). `IUnitOfWork` (in `Application/Abstractions/Repositories/`) declares `public const string UniqueViolationCode = "Persistence.UniqueViolation"` so handlers can reference the constant without depending on the Infrastructure `UnitOfWork` class. Query side is intentionally split:
- `Application/Queries/Player/FindPlayerByExternalId/` holds the cross-cutting query that's reused outside the gRPC layer.
- The remaining read-side handlers (`GetPlayerById`, `GetPlayersByIds`, `GetPlayerByExternalId`, `GetPlayerStatusHistory`, `WasPlayerActiveOn`, `ResolvePlayerByName`) currently live under `Presentation/GRPC/Player/<UseCase>/` next to the gRPC service that consumes them. They are still `IQueryHandler<,>` implementations dispatched through the standard pipeline — only their physical location differs. **If a query ever needs a non-gRPC consumer, lift it to `Application/Queries/Player/` (mirroring `FindPlayerByExternalId`); do not duplicate it.**

**Infrastructure (`Infrastructure/`)** — `PlayerDbContext`, persistence models + EF configurations, `PlayerRepository` (built on a generic `SynchronizedRepository` + `IPersistenceSynchronizer`), `UnitOfWork`, full outbox pipeline (see above), `FindPlayerByExternalId` query handler, and `PlayerAliasFuzzyQuery` (raw-SQL `pg_trgm` search). **`Migrations/` folder exists** with the initial migration `20260408160944_InitialSchema`; database is ready to stand up.

**Presentation (`Presentation/`)** — split into two gRPC services:
- `PlayerCommandGrpcService` — eight command RPCs, each with its own FluentValidation `IValidator<TRequest>` in `Validators/`.
- `PlayerQueryGrpcService` — six query RPCs.
- `Translators/` (`PlayerTranslator`, `PlayerAliasTranslator`, `PlayerStatusPeriodTranslator`) implement `ITranslator` and convert domain → proto. `Extensions/ProtoConverters.cs` handles primitive proto ↔ domain conversions (`DateOnly`, enums, value-object constructors). `Extensions/ErrorOrToRpcException.cs` is the `ErrorOr` → `RpcException` mapper used by every RPC at the end of the handler call.
- Interceptor chain is `ExceptionMappingInterceptor` only (no auth, no tenancy — see Architecture).

**Tests (`PlayerService.Tests/`)** — mirrors the production tree with coverage across Domain, Application (commands + queries + mappers), Infrastructure (repositories, persistence mappers, outbox, queries), and Presentation (translators, validators, gRPC). `Builders/` holds shared test data builders. The most recent commits added tests for the polling publisher; new code should land with corresponding tests in the matching folder.

### Notes on `ResolvePlayerByName`

The handler at `Presentation/GRPC/Player/ResolvePlayerByName/ResolvePlayerByNameQueryHandler.cs` uses `FromSqlInterpolated` against `player_aliases` directly because EF cannot express the `pg_trgm` `%` operator or `similarity()` function. The SQL ranks in PostgreSQL; the wire-level `score` field is recomputed in-process via a small Jaccard-on-trigrams helper so the response carries a comparable number without an extra round-trip. The `player_aliases.normalized_value` column and the GIN trigram index are load-bearing for this query — do not rename the column or drop the index without updating the raw SQL.

The DOB hint (year) is applied as a SQL-side `WHERE` clause filter inside `PlayerAliasFuzzyQuery`, not as a post-`LIMIT` filter. This means only aliases belonging to players born in the hinted year are returned from the database.

---

## Open Questions

| Question | Status |
|---|---|
| First EF migration — including raw SQL for `gin_trgm_ops` index | **Done.** `20260408160944_InitialSchema` creates all tables, indexes, and the GIN trigram index via `migrationBuilder.Sql`. |
| `ResolvePlayerByName` similarity threshold default | Pending — start with 0.4, tune from real data |
| Native-script alias support (e.g. 大谷翔平) — does `pg_trgm` handle it well enough? | Pending — validate on real data, fall back to ICU/phonetic if not |
| Lift query handlers out of `Presentation/` into `Application/Queries/` once a non-gRPC consumer appears | Deferred — currently only `FindPlayerByExternalId` lives in Application |
| Bulk ingestion command (`RegisterPlayersBatch`) for backfill | Deferred |
