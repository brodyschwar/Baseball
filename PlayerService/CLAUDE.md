# CLAUDE.md — Player Service

The golden source of truth for baseball player reference data. Read-heavy reference service — stores player identity, biographical attributes that are stable over a career, and the alias / external-ID surface that downstream services use to canonicalize feed data to our internal `PlayerId`.

Out of scope: rosters, team affiliation history, in-game stats, weight/physical-conditioning time series, salary, contract data.

---

## Architecture

**Clean Architecture + DDD + CQRS**, per the repo-wide conventions in the root `CLAUDE.md`. Dependency rule: Presentation → Application → Domain (zero framework refs). Infrastructure depends on Application abstractions only.

**Tech stack:** .NET 10, gRPC (`Grpc.AspNetCore`), PostgreSQL via EF Core 10 (Npgsql), `ErrorOr`, `FluentValidation`, Serilog. In-house CQRS dispatcher (no MediatR). Outbox → Kafka via `OutboxPollingPublisher`.

**No auth, no multi-tenancy.** Single-tenant repo; all data is global baseball reference. Interceptor chain is `ExceptionMappingInterceptor` only.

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
├── Value       (string, normalized)
├── Source      (string?, e.g. "mlb-stats-api", "retrosheet", "manual")
└── IsPrimary   (bool)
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

Standalone GUID. Minted via `PlayerId.New()`, rehydrated via `PlayerId.From(Guid)`. Player has no composite identity.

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
| `UpdatePlayerCoreAttributes` | name, height, debut date, birth city corrections. Renaming auto-updates the primary alias. |
| `AssignPlayerExternalId` | `(source, value)`. Conflict if `(source, value)` already exists on another player. |
| `RemovePlayerExternalId` | `(source)`. |
| `AddPlayerAlias` | `(value, source?)`. Normalizes; conflict if `(player, normalized value)` already exists. |
| `RemovePlayerAlias` | by `PlayerAliasId`. Cannot remove primary. |
| `PromotePlayerAliasToPrimary` | flips `IsPrimary` and demotes the previous primary. |
| `ChangePlayerStatus` | `(newStatus, effectiveFrom)`. Closes the current open period at `effectiveFrom` and opens a new one. Validates that `effectiveFrom` is not before the current period's start. |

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

---

## Invariants

- `DateOfBirth` is required and must be in the past.
- `DebutDate`, when set, must be on or after `DateOfBirth`.
- Exactly one `PlayerAlias` has `IsPrimary = true` at all times after registration.
- The primary alias's normalized value must equal the normalized form of `FullName`. Renaming the player rewrites it.
- `(Source, Value)` on `PlayerExternalId` is globally unique. Enforced by unique index + Application-layer conflict check.
- `(PlayerId, NormalizedAliasValue)` is unique per player.
- `StatusHistory` is non-empty, contiguous, non-overlapping, ordered by `EffectiveFrom`. Exactly one period has `EffectiveTo == null`.
- `ChangePlayerStatus.effectiveFrom` must be `>=` the open period's `EffectiveFrom`.

Invariant violations throw `DomainException`. Expected failures (not found, conflict, validation) flow through `ErrorOr` and never throw.

---

## Persistence Notes

- `PlayerInfo` (flat EF model) + `PlayerMapper` + `PlayerRehydrator`, per repo conventions.
- Owned-entity collections (or separate tables — TBD when scaffolding) for `PlayerStatusPeriod`, `PlayerAlias`, `PlayerExternalId`.
- Indexes:
  - `players (date_of_birth)` — supports DOB-hinted resolution.
  - `player_external_ids (source, value)` UNIQUE.
  - `player_aliases (player_id, normalized_value)` UNIQUE.
  - `player_aliases (normalized_value) USING GIN (gin_trgm_ops)` — fuzzy resolution.
  - `player_status_periods (player_id, effective_from)`.
- `pg_trgm` extension must be enabled in the migration that creates the alias index.

---

## Open Questions

| Question | Status |
|---|---|
| Owned-entity collections vs. separate tables for aliases / status periods | Pending — owned collections likely fine for v1 |
| `ResolvePlayerByName` similarity threshold default | Pending — start with 0.4, tune from real data |
| Native-script alias support (e.g. 大谷翔平) — does `pg_trgm` handle it well enough? | Pending — validate on real data, fall back to ICU/phonetic if not |
| Bulk ingestion command (`RegisterPlayersBatch`) for backfill | Deferred |
