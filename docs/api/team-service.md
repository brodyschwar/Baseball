# Team Service API

**Proto:** [`protos/team/v1/team_service.proto`](../../../Baseball.Contracts/protos/team/v1/team_service.proto)
**gRPC package:** `baseball.team.v1`
**Local port (Docker):** `localhost:5063`

Owns the canonical team identity: name, city, abbreviation, aliases, and external system IDs. Uses the **Temporal Identity Period Pattern** — team identity attributes are stored as a collection of time-bounded periods rather than directly on the aggregate, enabling historical queries like "what was this team called in 1994?".

Does **not** own league/division membership — that is per-season data owned by the Season Service.

---

## Enums

### `TeamExternalIdSource`

| Proto name | int |
|---|---|
| `TEAM_EXTERNAL_ID_SOURCE_UNSPECIFIED` | 0 |
| `TEAM_EXTERNAL_ID_SOURCE_MLB_STATS_API` | 1 |
| `TEAM_EXTERNAL_ID_SOURCE_RETROSHEET` | 2 |
| `TEAM_EXTERNAL_ID_SOURCE_RETRO_ID` | 3 |

### `IdentityChangeReason`

| Proto name | int | Description |
|---|---|---|
| `IDENTITY_CHANGE_REASON_UNSPECIFIED` | 0 | Sentinel — absent on founding period |
| `IDENTITY_CHANGE_REASON_RELOCATION` | 1 | Franchise moved cities (e.g. Expos → Nationals) |
| `IDENTITY_CHANGE_REASON_REBRAND` | 2 | Same city, new name (e.g. California Angels → Anaheim Angels) |

---

## Shared types

### `TeamExternalId`
```json
{
  "source": "TEAM_EXTERNAL_ID_SOURCE_MLB_STATS_API",
  "value": "string"
}
```

### `TeamAlias`
```json
{
  "alias_id": "string (GUID)",
  "value": "string",
  "normalized_value": "string",
  "source": "string",
  "is_primary": true
}
```
`normalized_value` is lowercased and accent-stripped (server-computed). `source` is optional.

### `TeamIdentityPeriod`

The identity (city/nickname/abbreviation) that was in effect during `[effective_from, effective_to)`.

```json
{
  "period_id": "string (GUID)",
  "city": "string",
  "nickname": "string",
  "abbreviation": "string",
  "change_reason": "IDENTITY_CHANGE_REASON_RELOCATION",
  "effective_from": { "year": 2005, "month": 4, "day": 1 },
  "effective_to": { "year": 2023, "month": 10, "day": 1 },
  "full_name": "Washington Nationals"
}
```
`city` is optional (some clubs have no city prefix). `change_reason` is absent on the founding period. `effective_to` is absent when this is the current open period. `full_name` is computed by the server as `"{city} {nickname}"` or just `"{nickname}"`.

### `TeamSummary` (lightweight)
```json
{
  "team_id": "string (GUID)",
  "current_full_name": "string",
  "current_abbreviation": "string",
  "current_city": "string",
  "current_nickname": "string"
}
```
`current_city` is optional.

### `Team` (full aggregate)
```json
{
  "team_id": "string (GUID)",
  "identity_history": [ /* TeamIdentityPeriod[] — all periods, oldest first */ ],
  "aliases": [ /* TeamAlias[] */ ],
  "external_ids": [ /* TeamExternalId[] */ ],
  "current_full_name": "string",
  "current_abbreviation": "string"
}
```

---

## Queries

gRPC service: `baseball.team.v1.TeamQueryService`

---

### `GetTeamById`

Returns the full team aggregate (all identity periods, aliases, external IDs).

**gRPC:** `/baseball.team.v1.TeamQueryService/GetTeamById`
**HTTP:** `GET /api/v1/teams/{team_id}`

**Request:**
```json
{ "team_id": "string (GUID)" }
```

**Response:**
```json
{ "team": { /* Team */ } }
```

---

### `GetTeamsByIds`

Batch hydration.

**gRPC:** `/baseball.team.v1.TeamQueryService/GetTeamsByIds`
**HTTP:** `GET /api/v1/teams/batch?team_ids=<guid>&team_ids=<guid>`

**Request:**
```json
{ "team_ids": ["string (GUID)", "..."] }
```

**Response:**
```json
{ "teams": [ /* Team[] */ ] }
```

---

### `GetTeamByExternalId`

Identity resolution — maps an external system ID to a canonical team record.

**gRPC:** `/baseball.team.v1.TeamQueryService/GetTeamByExternalId`
**HTTP:** `GET /api/v1/teams/by-external-id?source=<enum>&value=<string>`

**Request:**
```json
{
  "source": "TEAM_EXTERNAL_ID_SOURCE_MLB_STATS_API",
  "value": "120"
}
```

**Response:**
```json
{ "team": { /* Team */ } }
```

---

### `GetTeamIdentityOn`

Returns the single `TeamIdentityPeriod` active on a given date. This is the **primary read path** for historical consumers (Season Service, prediction models). Returns `NOT_FOUND` if the date precedes the franchise's founding period.

**gRPC:** `/baseball.team.v1.TeamQueryService/GetTeamIdentityOn`
**HTTP:** `GET /api/v1/teams/{team_id}/identity-on?date.year=<int>&date.month=<int>&date.day=<int>`

**Request:**
```json
{
  "team_id": "string (GUID)",
  "date": { "year": 2024, "month": 7, "day": 4 }
}
```

**Response:**
```json
{ "period": { /* TeamIdentityPeriod */ } }
```

---

### `ResolveTeamByName`

Fuzzy name resolution against the alias ledger. Returns scored candidates; the caller decides the acceptance threshold. `as_of_date` restricts to teams with an identity active on that date.

**gRPC:** `/baseball.team.v1.TeamQueryService/ResolveTeamByName`
**HTTP:** `GET /api/v1/teams/resolve?name=<string>&limit=<int>&as_of_date.year=<int>&as_of_date.month=<int>&as_of_date.day=<int>`

**Request:**
```json
{
  "name": "Washington Nationals",
  "as_of_date": { "year": 2024, "month": 4, "day": 1 },
  "limit": 10
}
```
`as_of_date` is optional.

**Response:**
```json
{
  "candidates": [
    {
      "team_id": "string (GUID)",
      "score": 0.98,
      "matched_alias": "Washington Nationals"
    }
  ]
}
```

---

### `GetAllTeams`

Summary list of all teams. `as_of_date` filters to teams with an identity active on that date.

**gRPC:** `/baseball.team.v1.TeamQueryService/GetAllTeams`
**HTTP:** `GET /api/v1/teams?as_of_date.year=<int>&as_of_date.month=<int>&as_of_date.day=<int>`

**Request:**
```json
{
  "as_of_date": { "year": 2024, "month": 1, "day": 1 }
}
```
`as_of_date` is optional.

**Response:**
```json
{ "teams": [ /* TeamSummary[] */ ] }
```

---

### `GetTeamSummariesByIds`

Batch lightweight summary lookup — returns current names only (no identity history). Designed for downstream services that need to display team names without hydrating the full aggregate.

**gRPC:** `/baseball.team.v1.TeamQueryService/GetTeamSummariesByIds`
**HTTP:** `GET /api/v1/teams/summaries?team_ids=<guid>&team_ids=<guid>`

**Request:**
```json
{
  "team_ids": ["string (GUID)", "string (GUID)"]
}
```

**Response:**
```json
{ "teams": [ /* TeamSummary[] */ ] }
```

**Validation:** `team_ids` must be non-empty; each element must be a valid GUID.

**Notes:** Returns an empty list when none of the IDs match — never `NOT_FOUND`. IDs with no matching team are silently omitted from the response.

---

## Commands

gRPC service: `baseball.team.v1.TeamCommandService`

All commands require authentication.

---

### `RegisterTeam`

Creates a new team with its founding identity period. Returns the server-generated `team_id`.

**gRPC:** `/baseball.team.v1.TeamCommandService/RegisterTeam`
**HTTP:** `POST /api/v1/teams`

**Request body:**
```json
{
  "city": "Washington",
  "nickname": "Nationals",
  "abbreviation": "WSH",
  "effective_from": { "year": 2005, "month": 4, "day": 4 },
  "initial_external_ids": [
    { "source": "TEAM_EXTERNAL_ID_SOURCE_MLB_STATS_API", "value": "120" }
  ]
}
```
`city` and `initial_external_ids` are optional.

**Response:**
```json
{ "team_id": "string (GUID)" }
```

---

### `ChangeTeamIdentity`

Opens a new identity period on an existing team (relocation or rebrand). Closes the current open period at `effective_from - 1 day`. Future-dated changes are allowed (teams pre-announce rebrands).

**gRPC:** `/baseball.team.v1.TeamCommandService/ChangeTeamIdentity`
**HTTP:** `POST /api/v1/teams/{team_id}/identity`

**Request body:**
```json
{
  "team_id": "string (GUID)",
  "city": "Washington",
  "nickname": "Nationals",
  "abbreviation": "WSH",
  "effective_from": { "year": 2005, "month": 4, "day": 4 },
  "change_reason": "IDENTITY_CHANGE_REASON_RELOCATION"
}
```
`city` is optional (empty string = no city prefix).

**Response:** `{}`

---

### `AssignTeamExternalId`

Attaches an external system ID. One ID per source; returns `ALREADY_EXISTS` if already mapped.

**gRPC:** `/baseball.team.v1.TeamCommandService/AssignTeamExternalId`
**HTTP:** `POST /api/v1/teams/{team_id}/external-ids`

**Request body:**
```json
{
  "team_id": "string (GUID)",
  "external_id": {
    "source": "TEAM_EXTERNAL_ID_SOURCE_RETROSHEET",
    "value": "WAS"
  }
}
```

**Response:** `{}`

---

### `RemoveTeamExternalId`

**gRPC:** `/baseball.team.v1.TeamCommandService/RemoveTeamExternalId`
**HTTP:** `DELETE /api/v1/teams/{team_id}/external-ids/{source}`

The `{source}` path segment accepts the proto enum name (e.g. `TEAM_EXTERNAL_ID_SOURCE_RETROSHEET`) or its integer value.

**Response:** `{}`

---

### `AddTeamAlias`

Adds a name alias for fuzzy resolution.

**gRPC:** `/baseball.team.v1.TeamCommandService/AddTeamAlias`
**HTTP:** `POST /api/v1/teams/{team_id}/aliases`

**Request body:**
```json
{
  "team_id": "string (GUID)",
  "value": "Nats",
  "source": "string"
}
```
`source` is optional.

**Response:**
```json
{ "alias_id": "string (GUID)" }
```

---

### `RemoveTeamAlias`

**gRPC:** `/baseball.team.v1.TeamCommandService/RemoveTeamAlias`
**HTTP:** `DELETE /api/v1/teams/{team_id}/aliases/{alias_id}`

**Response:** `{}`

---

### `PromoteTeamAliasToPrimary`

Marks an alias as the primary display name.

**gRPC:** `/baseball.team.v1.TeamCommandService/PromoteTeamAliasToPrimary`
**HTTP:** `POST /api/v1/teams/{team_id}/aliases/{alias_id}/promote`

**Response:** `{}`
