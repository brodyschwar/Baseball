# CLAUDE.md — Team Service

The canonical source of truth for baseball team identity. Owns the enduring franchise entity — the thread of continuity that persists across relocations, rebrands, and name changes. Read-heavy reference service; the primary contract it fulfills for downstream services is "given a `TeamId` and a date, what was this team called?"

Out of scope: league/division membership (Season Service), roster (future Roster Service), stadium assignment per season (Season Service), win/loss records, statistics.

---

## Architecture

**Clean Architecture + DDD + CQRS**, per the repo-wide conventions in the root `CLAUDE.md`. Dependency rule: Presentation → Application → Domain (zero framework refs). Infrastructure depends on Application abstractions only.

**Tech stack:** .NET 10, gRPC (`Grpc.AspNetCore`), PostgreSQL via EF Core 10 (Npgsql), `ErrorOr`, `FluentValidation`, Serilog. In-house CQRS dispatcher (no MediatR). Outbox → Kafka via `OutboxPollingPublisher`.

**No auth, no multi-tenancy.** Interceptor chain is `ExceptionMappingInterceptor` only.

Use `PlayerService` as the reference implementation for scaffolding — same layer structure, same conventions for persistence models, mappers, rehydrators, outbox, test layout, etc.

---

## Domain Model

### The core design challenge: temporal team identity

A team is one franchise entity — one `TeamId` — for its entire existence. But the publicly-visible attributes of that franchise change over time:

- **Relocations:** Montreal Expos → Washington Nationals (2005), Seattle Pilots → Milwaukee Brewers (1970), Washington Senators → Minnesota Twins (1961)
- **City rebrands in place:** California Angels → Anaheim Angels (1997) → Los Angeles Angels of Anaheim (2005) → Los Angeles Angels (2016)
- **Nickname changes:** rare in MLB, common in MiLB

The downstream contract that shapes everything: the Season Service stores `TeamId` against historical seasons. When the Game Data Service (future) or a prediction model needs to display a 1994 game, it asks: "what was `TeamId=<nationals-guid>` called on 1994-04-04?" The Team Service answers "Montreal Expos." The stable `TeamId` is what makes this historical join correct.

**Consequence:** team identity attributes that can change over a franchise's life must live in a temporal child entity, not directly on the aggregate root. The aggregate root holds only what is truly invariant: the `TeamId` itself, external IDs, and the alias ledger.

### Aggregate: `Team` (root)

```
Team (AggregateRoot<TeamId>)
├── IdentityHistory   (collection of TeamIdentityPeriod child entities)
├── Aliases           (collection of TeamAlias child entities)
└── ExternalIds       (collection of TeamExternalId value objects)
```

Derived properties (computed from the open period):
- `CurrentIdentity` → the `TeamIdentityPeriod` where `EffectiveTo == null`
- `CurrentFullName` → `"{City} {Nickname}"` from the open period, or just `"{Nickname}"` if `City` is null
- `CurrentAbbreviation` → from the open period

There is **no `Name` property directly on the aggregate root**. All name-shaped access goes through `CurrentIdentity` or `GetIdentityOn(date)`. This is the key architectural decision — it forces callers to be explicit about which point in time they want.

### Child entity: `TeamIdentityPeriod`

```
TeamIdentityPeriod (Entity<TeamIdentityPeriodId>)
├── City          (string?, e.g. "Boston", "Montreal" — nullable; some historical clubs had no city prefix)
├── Nickname      (string, e.g. "Red Sox", "Expos", "Angels")
├── Abbreviation  (string, 2–3 chars, e.g. "BOS", "MON", "LAA")
├── ChangeReason  (IdentityChangeReason? — null on the founding period)
├── EffectiveFrom (DateOnly)
└── EffectiveTo   (DateOnly?, null = current/open period)
```

**Why `City` and `Nickname` are separate, not a single `Name` string:**
- Enables "all teams ever in Los Angeles" queries (relevant for park-factor modeling: teams sharing a city often share a stadium, park effects).
- Enables nickname-only fuzzy search ("Angels" without knowing the city prefix).
- The full display name is always `{City} {Nickname}` or `{Nickname}` — fully derivable, no ambiguity.

**`IdentityChangeReason` enum:**
```
IdentityChangeReason
├── Relocation   — franchise moves to a different city (Expos → Nationals)
└── Rebrand      — same city, new name or abbreviation (Angels' various renames)
```

`ChangeReason` is `null` on the founding period (it's not a "change"). It is **informational only** — it does not affect any invariant. Its purpose is to let downstream consumers (and humans reading event history) understand *why* an identity changed, not just *what* changed. It also supports franchise-continuity logic: a `Relocation` is a much stronger signal that historical stats should be considered part of the same franchise thread than a `Rebrand`.

**The contiguity invariant:** identity periods follow the same strict rules as `PlayerStatusPeriod` — non-overlapping, contiguous, ordered by `EffectiveFrom`, exactly one open. A team always has exactly one active identity. There are no gaps: the day a new period opens is the day the previous one closes (`period[i].EffectiveTo == period[i+1].EffectiveFrom`).

**Future-dated changes:** Unlike `PlayerStatusPeriod` (which blocks `effectiveFrom > today`), `TeamIdentityPeriod` **allows future-dated changes**. Teams publicly announce relocations and rebrands in advance, sometimes years out (the A's Las Vegas move was announced years before it happened). Operators should be able to record the incoming identity at announcement time. The open period with `EffectiveTo != null` and `EffectiveTo > today` is the "announced but not yet in effect" state. `GetIdentityOn(today)` still returns the current period correctly; callers just need to use date-anchored queries rather than relying on the open period equating to the current calendar identity.

**Querying identity on a date:**
```
GetIdentityOn(date) → TeamIdentityPeriod?
```
Returns the period where `EffectiveFrom <= date AND (EffectiveTo IS NULL OR EffectiveTo > date)`. Returns `null` if `date` is before the franchise's founding period (i.e., before any recorded identity). Never throws — callers handle the null.

### Child entity: `TeamAlias`

```
TeamAlias (Entity<TeamAliasId>)
├── Value           (string, original form — preserves casing and script)
├── NormalizedValue (string, lowercased, accent-stripped — used for uniqueness and fuzzy matching)
├── Source          (string?, informational — e.g. "retrosheet", "mlb-stats-api", "manual")
└── IsPrimary       (bool)
```

**Aliases are global to the aggregate, not scoped to an identity period.** "Montreal Expos", "Expos", and "Washington Nationals" all live on the same Team aggregate. When a feed from the 1990s presents "MON", ingestion resolves it to `TeamId=<nationals-guid>` via the alias "MON". The Season Service then stores `TeamId=<nationals-guid>` for all 1994 games. To display the 1994 team name, it calls `GetTeamIdentityOn(teamId, 1994-04-04)` — which returns "Montreal Expos". The alias ledger and the identity history are complementary but separate concerns.

**Primary alias invariant:** exactly one alias has `IsPrimary = true`. The primary alias is auto-maintained by the aggregate to equal `CurrentFullName` (the full name from the open identity period). On `ChangeTeamIdentity`:
1. The aggregate checks whether the *old* full name is already a non-primary alias. If not, it adds one (so historical feed data that uses the old name continues to resolve).
2. It rewrites the primary alias value to the new full name.
3. It opens the new identity period.

This means identity changes are safe: the old name is never silently lost from the alias ledger. Operators can also manually call `AddTeamAlias` to add short forms ("Expos", "Nats"), historical variants, or Retrosheet codes ("MON", "WAS").

**`Source`** is optional and informational — who told us about this alias. Not part of identity; uniqueness is on `(TeamId, NormalizedValue)`.

### Value object: `TeamExternalId`

```
TeamExternalId (ValueObject)
├── Source  (TeamExternalIdSource enum)
└── Value   (string)
```

**`TeamExternalIdSource` enum (v1):** `MlbStatsApi`, `Retrosheet`, `RetroId`.

- `MlbStatsApi` → numeric team ID from the MLB Stats API.
- `Retrosheet` → Retrosheet team code (e.g., "MON", "WAS") — the abbreviation form used in their game-log files.
- `RetroId` → Retrosheet team ID (different from the code; used in their event files — e.g., "MON" vs. "MON72" for historical disambiguation).

Uniqueness: `(Source, Value)` is globally unique across all teams. Enforced by unique index + Application-layer conflict check on assignment, same pattern as `PlayerExternalId`.

### Value object: `TeamId`

Standalone GUID, `record struct TeamId(Guid Value)`. Minted via `TeamId.New()`; rehydrated via `TeamId.FromGuid(Guid)`. Identical pattern to `PlayerId`.

---

## Identity Resolution

The Team Service serves two lookup modes:

**1. Deterministic (preferred for modern data):**
`GetTeamByExternalId(source, value)` — keyed off the `TeamExternalId` collection. Used when a feed provides a structured ID (MLB Stats API team ID, Retrosheet code).

**2. Fuzzy (fallback for unstructured names):**
`ResolveTeamByName(name, asOfDate?, limit)` — uses `pg_trgm` on the `team_aliases.normalized_value` column, same approach as `ResolvePlayerByName` in Player Service. The `asOfDate` parameter, when provided, filters to only return teams whose identity history includes that date (useful for disambiguation when two teams share a similar name at different points in time). Returns scored candidates; caller decides the threshold.

The abbreviation on `TeamIdentityPeriod` is **not** the primary lookup mechanism (abbreviations can change and collide over time). Prefer external IDs for deterministic lookup.

---

## Use Cases

### Commands

| Command | Notes |
|---|---|
| `RegisterTeam` | `(city?, nickname, abbreviation, effectiveFrom, changeReason: null, initialExternalIds?)`. Creates the founding `TeamIdentityPeriod` with `ChangeReason = null`. Auto-creates the primary alias from the full name. Raises `TeamRegistered`. |
| `ChangeTeamIdentity` | `(teamId, city?, nickname, abbreviation, effectiveFrom, changeReason)`. Closes the open period at `effectiveFrom`, opens a new one. Auto-preserves the old full name as a non-primary alias if not already present. Rewrites the primary alias to the new full name. Raises `TeamIdentityChanged`. |
| `AssignTeamExternalId` | `(source, value)`. Conflict if `(source, value)` already exists on another team. Idempotent on exact match. Raises `TeamExternalIdAssigned`. |
| `RemoveTeamExternalId` | `(source)`. Idempotent. Raises `TeamExternalIdRemoved`. |
| `AddTeamAlias` | `(value, source?)`. Normalizes; conflict if `(teamId, normalizedValue)` already exists. Idempotent on exact match. Raises `TeamAliasAdded`. |
| `RemoveTeamAlias` | by `TeamAliasId`. Cannot remove the primary alias. Raises `TeamAliasRemoved`. |
| `PromoteTeamAliasToPrimary` | Flips `IsPrimary`, demotes the previous primary. Raises `TeamAliasPromoted`. Note: this does not update the identity period's full name — the identity period is the source of truth for the canonical name, and the primary alias tracks it. Use `ChangeTeamIdentity` to change the canonical name. |

### Queries

| Query | Notes |
|---|---|
| `GetTeamById(TeamId)` | Full team: all identity periods, all aliases, all external IDs. |
| `GetTeamsByIds(IEnumerable<TeamId>)` | Batch lookup for downstream services hydrating many teams at once. |
| `GetTeamByExternalId(source, value)` | Identity resolution by deterministic external ID. |
| `GetTeamIdentityOn(TeamId, DateOnly)` | Returns the `TeamIdentityPeriod` active on that date. **Primary read path for historical consumers** (Season Service, Game Data Service). Returns `NotFound` if date precedes the franchise's founding period. |
| `ResolveTeamByName(name, asOfDate?, limit)` | Fuzzy name resolution against the alias ledger. Returns scored candidates `(TeamId, score, matchedAlias)`. `asOfDate`, if provided, restricts to teams with an identity period active on that date. |
| `GetAllTeams(asOfDate?)` | List of all teams (or teams active on a given date). Returns summary projection (no nested history). |

---

## Domain Events

**Outbox topic:** `ref.baseball.teams`. Partition key: `TeamId`.

| Event | Discriminator |
|---|---|
| `TeamRegistered` | `team.registered` |
| `TeamIdentityChanged` | `team.identity-changed` |
| `TeamExternalIdAssigned` | `team.external-id-assigned` |
| `TeamExternalIdRemoved` | `team.external-id-removed` |
| `TeamAliasAdded` | `team.alias-added` |
| `TeamAliasRemoved` | `team.alias-removed` |
| `TeamAliasPromoted` | `team.alias-promoted` |

**`TeamIdentityChanged` payload must include:** old city, old nickname, old abbreviation, new city, new nickname, new abbreviation, `effectiveFrom`, `changeReason`. Downstream consumers subscribing to this event need both old and new to update any denormalized state (e.g., a read model that caches team names).

---

## Invariants

- `IdentityHistory` is non-empty at all times after registration.
- Exactly one `TeamIdentityPeriod` has `EffectiveTo == null`.
- Periods are contiguous, non-overlapping, and ordered by `EffectiveFrom`. Adjacent periods share an exact boundary: `period[i].EffectiveTo == period[i+1].EffectiveFrom`.
- `ChangeTeamIdentity.effectiveFrom` must be `>=` the current open period's `EffectiveFrom`. (Can be future-dated; no `<= today` restriction — see design note above.)
- Exactly one `TeamAlias` has `IsPrimary = true` at all times after registration.
- The primary alias's `NormalizedValue` must equal `Normalize(CurrentFullName)`. Enforced in `ValidateInvariants()` during rehydration and after any mutation that affects the primary alias or the open identity period.
- `(TeamId, NormalizedAliasValue)` is unique per team.
- `(Source, Value)` on `TeamExternalId` is globally unique. Enforced by unique index + Application-layer conflict check.

Invariant violations throw `DomainException`. Expected failures (not found, conflict, validation) flow through `ErrorOr` and never throw.

---

## Persistence Notes

- Tables: `teams`, `team_identity_periods`, `team_aliases`, `team_external_ids`, `outbox_messages`. Separate tables (not owned collections) for the same reasons as PlayerService — keeps indexes first-class and the fuzzy-query read path clean.
- Persistence models: `TeamPersistenceModel`, `TeamIdentityPeriodPersistenceModel`, `TeamAliasPersistenceModel`, `TeamExternalIdPersistenceModel`. Hand-written `TeamMapper` and `TeamRehydrator` in `Infrastructure/Persistence/Mappers/`.
- **`TeamDbContext`** implements `ITeamDbContext` (write surface) and `ITeamDbQueryContext` (read surface, `AsNoTracking()`). Query handlers depend on `ITeamDbQueryContext`.
- **Indexes:**
  - `team_identity_periods (team_id, effective_from)` — `GetTeamIdentityOn` queries.
  - `team_identity_periods (team_id) WHERE effective_to IS NULL` (partial) — current identity lookups.
  - `team_aliases (team_id, normalized_value)` UNIQUE.
  - `team_aliases (normalized_value) USING GIN (gin_trgm_ops)` — fuzzy resolution.
  - `team_external_ids (source, value)` UNIQUE.
- **`pg_trgm`** declared via `HasPostgresExtension("pg_trgm")` in `OnModelCreating`. GIN index created via raw `migrationBuilder.Sql(...)` in the initial migration, same as PlayerService.
- Database: `baseball_teams`. Add to `docker-compose.yml` postgres init scripts alongside the existing `baseball_players` database.

### `GetTeamIdentityOn` query implementation note

This is a hot read path. The SQL is straightforward:

```sql
SELECT *
FROM team_identity_periods
WHERE team_id = @teamId
  AND effective_from <= @date
  AND (effective_to IS NULL OR effective_to > @date)
LIMIT 1
```

The partial index on `effective_to IS NULL` covers the common "current identity" case (when `@date = today`). The compound index on `(team_id, effective_from)` covers range scans for historical dates. Implement this as a dedicated `IQueryHandler` in Infrastructure (like `FindPlayerByExternalId` in PlayerService) — not raw SQL, just a simple LINQ query against `ITeamDbQueryContext`.

---

## Open Questions

| Question | Status |
|---|---|
| Should `ChangeTeamIdentity` auto-add the old full name as a non-primary alias, or require the caller to explicitly call `AddTeamAlias`? | **Decided: auto-add.** Protects against accidentally breaking historical alias resolution on every identity change. Caller can always remove the alias explicitly if unwanted. |
| Future-dated `ChangeTeamIdentity` — allow or block? | **Decided: allow.** Teams publicly pre-announce identity changes. Blocking future-dates would force operators to remember to record the change on exactly the right day. The `GetTeamIdentityOn(teamId, today)` path is always correct regardless. |
| `ResolveTeamByName` similarity threshold default | Pending — start with 0.4 (same as PlayerService), tune from real data. Team names are less ambiguous than player names; threshold may need to be higher. |
| `RetroId` vs `Retrosheet` external ID source — are these always distinct, or can a team have both? | Pending — validate against actual Retrosheet data. May need a third `RetroEventFileId` source enum value. |
| Bulk ingestion command (`RegisterTeamsBatch`) for backfill | Deferred. |

---

## Implementation Status

**Complete.** All four layers are scaffolded and the EF Core initial migration is in place.

### What is built

- **Domain:** `Team` aggregate root with `IdentityHistory`, `Aliases`, and `ExternalIds` collections; `TeamIdentityPeriod`, `TeamAlias`, `TeamExternalId`, `TeamId`, `TeamAliasId`, `TeamIdentityPeriodId` value objects; all domain events with `OutboxEventTypeAttribute` discriminators; `IdentityChangeReason` and `TeamExternalIdSource` enums.
- **Application:** Command handlers for all seven commands (`RegisterTeam`, `ChangeTeamIdentity`, `AssignTeamExternalId`, `RemoveTeamExternalId`, `AddTeamAlias`, `RemoveTeamAlias`, `PromoteTeamAliasToPrimary`); CQRS abstractions (`ICommand`, `IQuery`, `ICommandHandler`, `IQueryHandler`, `IRepository`, `IUnitOfWork`).
- **Infrastructure:** `TeamDbContext` (implements `ITeamDbContext` + `ITeamDbQueryContext`); `TeamPersistenceModel`, `TeamIdentityPeriodPersistenceModel`, `TeamAliasPersistenceModel`, `TeamExternalIdPersistenceModel`; hand-written `TeamMapper` and `TeamRehydrator`; `TeamRepository`, `UnitOfWork`; outbox pipeline (`OutboxWriter`, `OutboxPoller`, `OutboxMessageDispatcher`, `OutboxPollingPublisher`); `FindTeamByExternalIdQueryHandler` and `TeamAliasFuzzyQuery` in `Infrastructure/Queries/`; `pg_trgm` extension and GIN index declared in the initial migration.
- **Presentation:** `TeamCommandGrpcService` and `TeamQueryGrpcService`; query handlers for all six queries (`GetTeamById`, `GetTeamsByIds`, `GetTeamByExternalId`, `GetTeamIdentityOn`, `ResolveTeamByName`, `GetAllTeams`); `ExceptionMappingInterceptor`; FluentValidation validators for every request; `TeamTranslator`, `TeamIdentityPeriodTranslator`, `TeamAliasTranslator`.
- **EF Core migration:** `20260408223313_InitialSchema` — creates `teams`, `team_identity_periods`, `team_aliases`, `team_external_ids`, `outbox_messages` tables with all indexes documented above, including the `pg_trgm` GIN index via raw SQL.
