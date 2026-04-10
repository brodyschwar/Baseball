# League Service API

**Proto:** [`protos/league/v1/league_service.proto`](../../../Baseball.Contracts/protos/league/v1/league_service.proto)
**gRPC package:** `baseball.league.v1`
**Local port (Docker):** `localhost:5065`

Owns the canonical league identity and its hierarchical structure: leagues contain conferences which contain divisions. League structure is versioned using temporal periods (`LeagueStructure`) — callers can query the structure that was in effect on any historical date. This is important for backtesting prediction models against the correct alignment.

---

## Enums

### `LeagueExternalIdSource`

| Proto name | int |
|---|---|
| `LEAGUE_EXTERNAL_ID_SOURCE_UNSPECIFIED` | 0 |
| `LEAGUE_EXTERNAL_ID_SOURCE_MLB_STATS_API` | 1 |
| `LEAGUE_EXTERNAL_ID_SOURCE_RETROSHEET` | 2 |

---

## Shared types

### `LeagueExternalId`
```json
{
  "source": "LEAGUE_EXTERNAL_ID_SOURCE_MLB_STATS_API",
  "value": "string"
}
```

### `Division`
```json
{
  "division_id": "string (GUID)",
  "conference_id": "string (GUID)",
  "name": "string"
}
```

### `Conference`
```json
{
  "conference_id": "string (GUID)",
  "name": "string",
  "divisions": [ /* Division[] */ ]
}
```

### `LeagueStructure`

A temporal structural period — all conferences/divisions within share the same `[effective_from, effective_to)` lifespan.

```json
{
  "structure_id": "string (GUID)",
  "effective_from": { "year": 1994, "month": 1, "day": 1 },
  "effective_to": { "year": 2012, "month": 12, "day": 31 },
  "conferences": [ /* Conference[] */ ]
}
```
`effective_to` is absent when the structure is currently active (open end).

### `League` (full aggregate)
```json
{
  "league_id": "string (GUID)",
  "name": "American League",
  "abbreviation": "AL",
  "structures": [ /* LeagueStructure[] — all periods, oldest first */ ],
  "external_ids": [ /* LeagueExternalId[] */ ]
}
```

### `LeagueSummary` (lightweight)
```json
{
  "league_id": "string (GUID)",
  "name": "American League",
  "abbreviation": "AL"
}
```

### `DivisionDetail`

Extended division info returned by `GetDivisionById` — includes all parent IDs for hierarchy navigation.

```json
{
  "division_id": "string (GUID)",
  "conference_id": "string (GUID)",
  "structure_id": "string (GUID)",
  "league_id": "string (GUID)",
  "name": "AL East"
}
```

---

## Queries

gRPC service: `baseball.league.v1.LeagueQueryService`

---

### `GetLeagueById`

Returns the full league aggregate: all structural periods with their conferences and divisions.

**gRPC:** `/baseball.league.v1.LeagueQueryService/GetLeagueById`
**HTTP:** `GET /api/v1/leagues/{league_id}`

**Request:**
```json
{ "league_id": "string (GUID)" }
```

**Response:**
```json
{ "league": { /* League */ } }
```

---

### `GetLeagueByExternalId`

Identity resolution. Returns the `league_id` GUID only — not the full aggregate.

**gRPC:** `/baseball.league.v1.LeagueQueryService/GetLeagueByExternalId`
**HTTP:** `GET /api/v1/leagues/by-external-id?source=<enum>&value=<string>`

**Request:**
```json
{
  "source": "LEAGUE_EXTERNAL_ID_SOURCE_MLB_STATS_API",
  "value": "103"
}
```

**Response:**
```json
{ "league_id": "string (GUID)" }
```

---

### `GetLeagueStructureOn`

**Hot read path for Season Service.** Returns the single `LeagueStructure` active on the given date — the conferences and divisions in effect on that day. Returns `NOT_FOUND` if no structure was active on that date.

**gRPC:** `/baseball.league.v1.LeagueQueryService/GetLeagueStructureOn`
**HTTP:** `GET /api/v1/leagues/{league_id}/structure-on?date.year=<int>&date.month=<int>&date.day=<int>`

**Request:**
```json
{
  "league_id": "string (GUID)",
  "date": { "year": 1994, "month": 7, "day": 1 }
}
```

**Response:**
```json
{ "structure": { /* LeagueStructure */ } }
```

---

### `GetAllLeagues`

Summary list of all leagues. Suitable for dropdowns and admin UIs.

**gRPC:** `/baseball.league.v1.LeagueQueryService/GetAllLeagues`
**HTTP:** `GET /api/v1/leagues`

**Request:** `{}`

**Response:**
```json
{ "leagues": [ /* LeagueSummary[] */ ] }
```

---

### `GetDivisionById`

Lookup a single division by ID and get its full hierarchy context (conference, structure, league). Used by the Season Service when validating team-to-division assignment. Lives at a top-level path because callers hold a `division_id` without knowing the parent league.

**gRPC:** `/baseball.league.v1.LeagueQueryService/GetDivisionById`
**HTTP:** `GET /api/v1/divisions/{division_id}`

**Request:**
```json
{ "division_id": "string (GUID)" }
```

**Response:**
```json
{ "division": { /* DivisionDetail */ } }
```

---

## Commands

gRPC service: `baseball.league.v1.LeagueCommandService`

All commands require authentication.

---

### `RegisterLeague`

Creates a new league. Returns the server-generated `league_id`. Does **not** create any structure — call `AddLeagueStructure` next to define the initial conference/division layout.

**gRPC:** `/baseball.league.v1.LeagueCommandService/RegisterLeague`
**HTTP:** `POST /api/v1/leagues`

**Request body:**
```json
{
  "name": "American League",
  "abbreviation": "AL",
  "initial_external_ids": [
    { "source": "LEAGUE_EXTERNAL_ID_SOURCE_MLB_STATS_API", "value": "103" }
  ]
}
```
`initial_external_ids` is optional.

**Response:**
```json
{ "league_id": "string (GUID)" }
```

---

### `AddLeagueStructure`

Opens a new structural period. Requires any previous active structure to be deactivated first — only one open structure is allowed at a time. Returns the server-generated `structure_id`.

**gRPC:** `/baseball.league.v1.LeagueCommandService/AddLeagueStructure`
**HTTP:** `POST /api/v1/leagues/{league_id}/structures`

**Request body:**
```json
{
  "league_id": "string (GUID)",
  "effective_from": { "year": 1994, "month": 1, "day": 1 }
}
```

**Response:**
```json
{ "structure_id": "string (GUID)" }
```

---

### `DeactivateLeagueStructure`

Closes an active structure by setting its `effective_to` date.

**gRPC:** `/baseball.league.v1.LeagueCommandService/DeactivateLeagueStructure`
**HTTP:** `POST /api/v1/leagues/{league_id}/structures/{structure_id}/deactivate`

**Request body:**
```json
{
  "league_id": "string (GUID)",
  "structure_id": "string (GUID)",
  "effective_to": { "year": 1993, "month": 12, "day": 31 }
}
```

**Response:** `{}`

---

### `AddConference`

Adds a conference to an existing structure. Returns the server-generated `conference_id`.

**gRPC:** `/baseball.league.v1.LeagueCommandService/AddConference`
**HTTP:** `POST /api/v1/leagues/{league_id}/structures/{structure_id}/conferences`

**Request body:**
```json
{
  "league_id": "string (GUID)",
  "structure_id": "string (GUID)",
  "name": "American League East"
}
```

**Response:**
```json
{ "conference_id": "string (GUID)" }
```

---

### `AddDivision`

Adds a division to a conference within a structure. Returns the server-generated `division_id`.

**gRPC:** `/baseball.league.v1.LeagueCommandService/AddDivision`
**HTTP:** `POST /api/v1/leagues/{league_id}/structures/{structure_id}/conferences/{conference_id}/divisions`

**Request body:**
```json
{
  "league_id": "string (GUID)",
  "structure_id": "string (GUID)",
  "conference_id": "string (GUID)",
  "name": "AL East"
}
```

**Response:**
```json
{ "division_id": "string (GUID)" }
```

---

### `RenameLeague`

**gRPC:** `/baseball.league.v1.LeagueCommandService/RenameLeague`
**HTTP:** `PATCH /api/v1/leagues/{league_id}`

**Request body:**
```json
{
  "league_id": "string (GUID)",
  "new_name": "string"
}
```

**Response:** `{}`

---

### `RenameConference`

**gRPC:** `/baseball.league.v1.LeagueCommandService/RenameConference`
**HTTP:** `PATCH /api/v1/leagues/{league_id}/structures/conferences/{conference_id}`

**Request body:**
```json
{
  "league_id": "string (GUID)",
  "conference_id": "string (GUID)",
  "new_name": "string"
}
```

**Response:** `{}`

---

### `RenameDivision`

**gRPC:** `/baseball.league.v1.LeagueCommandService/RenameDivision`
**HTTP:** `PATCH /api/v1/leagues/{league_id}/structures/divisions/{division_id}`

**Request body:**
```json
{
  "league_id": "string (GUID)",
  "division_id": "string (GUID)",
  "new_name": "string"
}
```

**Response:** `{}`

---

### `AssignLeagueExternalId`

Attaches an external system ID. One ID per source; returns `ALREADY_EXISTS` if already mapped.

**gRPC:** `/baseball.league.v1.LeagueCommandService/AssignLeagueExternalId`
**HTTP:** `POST /api/v1/leagues/{league_id}/external-ids`

**Request body:**
```json
{
  "league_id": "string (GUID)",
  "source": "LEAGUE_EXTERNAL_ID_SOURCE_RETROSHEET",
  "value": "NL"
}
```

**Response:** `{}`

---

### `RemoveLeagueExternalId`

**gRPC:** `/baseball.league.v1.LeagueCommandService/RemoveLeagueExternalId`
**HTTP:** `DELETE /api/v1/leagues/{league_id}/external-ids/{source}`

The `{source}` path segment accepts the proto enum name (e.g. `LEAGUE_EXTERNAL_ID_SOURCE_RETROSHEET`) or its integer value.

**Response:** `{}`
