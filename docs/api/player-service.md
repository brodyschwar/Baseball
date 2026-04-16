# Player Service API

**Proto:** [`protos/player/v1/player_service.proto`](../../../Baseball.Contracts/protos/player/v1/player_service.proto)
**gRPC package:** `baseball.player.v1`
**Local port (Docker):** `localhost:5062`

Owns canonical player identity: name, date of birth, physical attributes, aliases, external system IDs, and career status history. Does **not** own roster/team affiliation — that is a Season Service concern.

---

## Enums

### `BattingHandedness`

| Proto name | int |
|---|---|
| `BATTING_HANDEDNESS_UNSPECIFIED` | 0 |
| `BATTING_HANDEDNESS_LEFT` | 1 |
| `BATTING_HANDEDNESS_RIGHT` | 2 |
| `BATTING_HANDEDNESS_SWITCH` | 3 |

### `ThrowingHandedness`

| Proto name | int |
|---|---|
| `THROWING_HANDEDNESS_UNSPECIFIED` | 0 |
| `THROWING_HANDEDNESS_LEFT` | 1 |
| `THROWING_HANDEDNESS_RIGHT` | 2 |

### `PlayerStatus`

| Proto name | int | Description |
|---|---|---|
| `PLAYER_STATUS_UNSPECIFIED` | 0 | Sentinel — do not send |
| `PLAYER_STATUS_ACTIVE` | 1 | Currently playing |
| `PLAYER_STATUS_INACTIVE` | 2 | On IL or otherwise not rostered |
| `PLAYER_STATUS_RETIRED` | 3 | Retired |
| `PLAYER_STATUS_DECEASED` | 4 | |

### `PlayerExternalIdSource`

| Proto name | int |
|---|---|
| `PLAYER_EXTERNAL_ID_SOURCE_UNSPECIFIED` | 0 |
| `PLAYER_EXTERNAL_ID_SOURCE_MLB_STATS_API` | 1 |
| `PLAYER_EXTERNAL_ID_SOURCE_RETROSHEET` | 2 |

---

## Shared types

### `FullName`
```json
{
  "first": "string",
  "middle": "string",
  "last": "string",
  "suffix": "string"
}
```
`middle` and `suffix` are optional.

### `BirthCity`
```json
{
  "city": "string",
  "region": "string",
  "country": "string"
}
```
`region` is optional (state/province; null for many international cities).

### `PlayerExternalId`
```json
{
  "source": "PLAYER_EXTERNAL_ID_SOURCE_MLB_STATS_API",
  "value": "string"
}
```

### `PlayerAlias`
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

### `PlayerStatusPeriod`
```json
{
  "period_id": "string (GUID)",
  "status": "PLAYER_STATUS_ACTIVE",
  "effective_from": { "year": 2020, "month": 4, "day": 1 },
  "effective_to": { "year": 2023, "month": 11, "day": 4 }
}
```
`effective_to` is absent when the period is still open (current status).

### `Player` (full aggregate)
```json
{
  "player_id": "string (GUID)",
  "full_name": { "first": "Juan", "last": "Soto" },
  "date_of_birth": { "year": 1998, "month": 10, "day": 25 },
  "birth_city": { "city": "Santo Domingo", "country": "Dominican Republic" },
  "height_inches": 73,
  "batting_handedness": "BATTING_HANDEDNESS_LEFT",
  "throwing_handedness": "THROWING_HANDEDNESS_LEFT",
  "debut_date": { "year": 2018, "month": 6, "day": 16 },
  "current_status": "PLAYER_STATUS_ACTIVE",
  "status_history": [ /* PlayerStatusPeriod[] */ ],
  "aliases": [ /* PlayerAlias[] */ ],
  "external_ids": [ /* PlayerExternalId[] */ ]
}
```
`height_inches = 0` means not recorded. `debut_date` is absent when unknown.

---

## Queries

gRPC service: `baseball.player.v1.PlayerQueryService`

---

### `GetPlayerById`

Returns the full player aggregate.

**gRPC:** `/baseball.player.v1.PlayerQueryService/GetPlayerById`
**HTTP:** `GET /api/v1/players/{player_id}`

**Request:**
```json
{ "player_id": "string (GUID)" }
```

**Response:**
```json
{ "player": { /* Player */ } }
```

---

### `GetPlayersByIds`

Batch hydration for loading many players in one call.

**gRPC:** `/baseball.player.v1.PlayerQueryService/GetPlayersByIds`
**HTTP:** `GET /api/v1/players/batch?player_ids=<guid>&player_ids=<guid>`

**Request:**
```json
{ "player_ids": ["string (GUID)", "..."] }
```

**Response:**
```json
{ "players": [ /* Player[] */ ] }
```

---

### `GetPlayerByExternalId`

Identity resolution — maps an external system ID to a canonical player record.

**gRPC:** `/baseball.player.v1.PlayerQueryService/GetPlayerByExternalId`
**HTTP:** `GET /api/v1/players/by-external-id?source=<enum>&value=<string>`

**Request:**
```json
{
  "source": "PLAYER_EXTERNAL_ID_SOURCE_MLB_STATS_API",
  "value": "665742"
}
```

**Response:**
```json
{ "player": { /* Player */ } }
```

---

### `ResolvePlayerByName`

Fuzzy name resolution via trigram similarity against the alias ledger. Returns scored candidates; the caller decides the acceptance threshold. `date_of_birth_hint` narrows the search when multiple players share a name.

**gRPC:** `/baseball.player.v1.PlayerQueryService/ResolvePlayerByName`
**HTTP:** `GET /api/v1/players/resolve?name=<string>&limit=<int>&date_of_birth_hint.year=<int>&date_of_birth_hint.month=<int>&date_of_birth_hint.day=<int>`

**Request:**
```json
{
  "name": "Juan Soto",
  "date_of_birth_hint": { "year": 1998, "month": 0, "day": 0 },
  "limit": 10
}
```
`date_of_birth_hint` is optional. `month: 0, day: 0` means year-only.

**Response:**
```json
{
  "candidates": [
    {
      "player_id": "string (GUID)",
      "score": 0.97,
      "matched_alias": "Juan Soto"
    }
  ]
}
```

---

### `WasPlayerActiveOn`

Returns whether the player had `PLAYER_STATUS_ACTIVE` on a given date.

**gRPC:** `/baseball.player.v1.PlayerQueryService/WasPlayerActiveOn`
**HTTP:** `GET /api/v1/players/{player_id}/active-on?date.year=<int>&date.month=<int>&date.day=<int>`

**Request:**
```json
{
  "player_id": "string (GUID)",
  "date": { "year": 2024, "month": 7, "day": 4 }
}
```

**Response:**
```json
{
  "was_active": true,
  "status_on_date": "PLAYER_STATUS_ACTIVE"
}
```

---

### `GetPlayerStatusHistory`

Returns all `PlayerStatusPeriod` records for a player in chronological order.

**gRPC:** `/baseball.player.v1.PlayerQueryService/GetPlayerStatusHistory`
**HTTP:** `GET /api/v1/players/{player_id}/status-history`

**Request:**
```json
{ "player_id": "string (GUID)" }
```

**Response:**
```json
{ "periods": [ /* PlayerStatusPeriod[] */ ] }
```

---

## Commands

gRPC service: `baseball.player.v1.PlayerCommandService`

All commands require authentication.

---

### `RegisterPlayer`

Creates a new player. Returns the server-generated `player_id`.

**gRPC:** `/baseball.player.v1.PlayerCommandService/RegisterPlayer`
**HTTP:** `POST /api/v1/players`

**Request body:**
```json
{
  "full_name": { "first": "Juan", "last": "Soto" },
  "date_of_birth": { "year": 1998, "month": 10, "day": 25 },
  "birth_city": { "city": "Santo Domingo", "country": "Dominican Republic" },
  "batting_handedness": "BATTING_HANDEDNESS_LEFT",
  "throwing_handedness": "THROWING_HANDEDNESS_LEFT",
  "height_inches": 73,
  "debut_date": { "year": 2018, "month": 6, "day": 16 },
  "initial_external_ids": [
    { "source": "PLAYER_EXTERNAL_ID_SOURCE_MLB_STATS_API", "value": "665742" }
  ]
}
```
`height_inches`, `debut_date`, and `initial_external_ids` are optional.

**Response:**
```json
{ "player_id": "string (GUID)" }
```

---

### `UpdatePlayerCoreAttributes`

Corrects mutable attributes (name, height, debut date, birth city). All fields replace the current value. `BattingHandedness` and `ThrowingHandedness` are immutable after registration.

**gRPC:** `/baseball.player.v1.PlayerCommandService/UpdatePlayerCoreAttributes`
**HTTP:** `PUT /api/v1/players/{player_id}`

**Request body:**
```json
{
  "player_id": "string (GUID)",
  "full_name": { "first": "Juan", "last": "Soto" },
  "height_inches": 74,
  "debut_date": { "year": 2018, "month": 6, "day": 16 },
  "birth_city": { "city": "Santo Domingo", "country": "Dominican Republic" }
}
```

**Response:** `{}`

---

### `AssignPlayerExternalId`

Attaches an external system ID to a player. One ID per source; returns `ALREADY_EXISTS` if the source is already mapped.

**gRPC:** `/baseball.player.v1.PlayerCommandService/AssignPlayerExternalId`
**HTTP:** `POST /api/v1/players/{player_id}/external-ids`

**Request body:**
```json
{
  "player_id": "string (GUID)",
  "external_id": {
    "source": "PLAYER_EXTERNAL_ID_SOURCE_RETROSHEET",
    "value": "sotoj001"
  }
}
```

**Response:** `{}`

---

### `RemovePlayerExternalId`

**gRPC:** `/baseball.player.v1.PlayerCommandService/RemovePlayerExternalId`
**HTTP:** `DELETE /api/v1/players/{player_id}/external-ids/{source}`

The `{source}` path segment accepts the proto enum name (e.g. `PLAYER_EXTERNAL_ID_SOURCE_RETROSHEET`) or its integer value.

**Response:** `{}`

---

### `AddPlayerAlias`

Adds a name alias to the player's alias ledger for fuzzy resolution.

**gRPC:** `/baseball.player.v1.PlayerCommandService/AddPlayerAlias`
**HTTP:** `POST /api/v1/players/{player_id}/aliases`

**Request body:**
```json
{
  "player_id": "string (GUID)",
  "value": "Juan Soto",
  "source": "string"
}
```
`source` is optional (informational, e.g. `"mlb-stats-api"`).

**Response:**
```json
{ "alias_id": "string (GUID)" }
```

---

### `RemovePlayerAlias`

**gRPC:** `/baseball.player.v1.PlayerCommandService/RemovePlayerAlias`
**HTTP:** `DELETE /api/v1/players/{player_id}/aliases/{alias_id}`

**Response:** `{}`

---

### `PromotePlayerAliasToPrimary`

Marks an alias as the primary display name for this player.

**gRPC:** `/baseball.player.v1.PlayerCommandService/PromotePlayerAliasToPrimary`
**HTTP:** `POST /api/v1/players/{player_id}/aliases/{alias_id}/promote`

**Response:** `{}`

---

### `ChangePlayerStatus`

Closes the current open `PlayerStatusPeriod` at `effective_from - 1 day` and opens a new period with the given status. Historical back-dating is allowed; future-dating is **not** (a player cannot be declared retired before it happens).

**gRPC:** `/baseball.player.v1.PlayerCommandService/ChangePlayerStatus`
**HTTP:** `POST /api/v1/players/{player_id}/status`

**Request body:**
```json
{
  "player_id": "string (GUID)",
  "new_status": "PLAYER_STATUS_RETIRED",
  "effective_from": { "year": 2024, "month": 11, "day": 4 }
}
```

**Response:** `{}`

---

### `InsertPlayerStatusPeriod`

Inserts a status period into a player's status history with explicit `effective_from` and optional `effective_to` bounds. Use this to back-fill or correct historical periods. If `effective_to` is omitted, this replaces the current open (tail) period.

**gRPC:** `/baseball.player.v1.PlayerCommandService/InsertPlayerStatusPeriod`
**HTTP:** `POST /api/v1/players/{player_id}/status-history`

**Request body:**
```json
{
  "player_id": "string (GUID)",
  "status": "PLAYER_STATUS_INACTIVE",
  "effective_from": { "year": 2023, "month": 5, "day": 1 },
  "effective_to": { "year": 2023, "month": 9, "day": 30 }
}
```
`effective_to` is optional. Omitting it makes this a tail insert that opens a new current period.

**Response:** `{}`

---

### `RemovePlayerStatusPeriod`

Removes a specific status period from a player's status history by `period_id`. The service enforces history integrity — not all periods can be removed (e.g., the sole remaining period).

**gRPC:** `/baseball.player.v1.PlayerCommandService/RemovePlayerStatusPeriod`
**HTTP:** `DELETE /api/v1/players/{player_id}/status-history/{period_id}`

**Response:** `{}`
