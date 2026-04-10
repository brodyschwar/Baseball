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

**gRPC method:** `/baseball.player.v1.PlayerQueryService/GetPlayerById`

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

**gRPC method:** `/baseball.player.v1.PlayerQueryService/GetPlayersByIds`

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

**gRPC method:** `/baseball.player.v1.PlayerQueryService/GetPlayerByExternalId`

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

**gRPC method:** `/baseball.player.v1.PlayerQueryService/ResolvePlayerByName`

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

**gRPC method:** `/baseball.player.v1.PlayerQueryService/WasPlayerActiveOn`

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

**gRPC method:** `/baseball.player.v1.PlayerQueryService/GetPlayerStatusHistory`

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

**gRPC method:** `/baseball.player.v1.PlayerCommandService/RegisterPlayer`

**Request:**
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

Corrects mutable attributes (name, height, debut date, birth city). All fields replace the current value.

**gRPC method:** `/baseball.player.v1.PlayerCommandService/UpdatePlayerCoreAttributes`

**Request:**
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

**gRPC method:** `/baseball.player.v1.PlayerCommandService/AssignPlayerExternalId`

**Request:**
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

**gRPC method:** `/baseball.player.v1.PlayerCommandService/RemovePlayerExternalId`

**Request:**
```json
{
  "player_id": "string (GUID)",
  "source": "PLAYER_EXTERNAL_ID_SOURCE_RETROSHEET"
}
```

**Response:** `{}`

---

### `AddPlayerAlias`

Adds a name alias to the player's alias ledger for fuzzy resolution.

**gRPC method:** `/baseball.player.v1.PlayerCommandService/AddPlayerAlias`

**Request:**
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

**gRPC method:** `/baseball.player.v1.PlayerCommandService/RemovePlayerAlias`

**Request:**
```json
{
  "player_id": "string (GUID)",
  "alias_id": "string (GUID)"
}
```

**Response:** `{}`

---

### `PromotePlayerAliasToPrimary`

Marks an alias as the primary display name for this player.

**gRPC method:** `/baseball.player.v1.PlayerCommandService/PromotePlayerAliasToPrimary`

**Request:**
```json
{
  "player_id": "string (GUID)",
  "alias_id": "string (GUID)"
}
```

**Response:** `{}`

---

### `ChangePlayerStatus`

Opens a new `PlayerStatusPeriod` with the given status and `effective_from` date. Closes the current open period at `effective_from - 1 day`. Historical back-dating is allowed; future-dating is **not** (a player cannot be declared retired before it happens).

**gRPC method:** `/baseball.player.v1.PlayerCommandService/ChangePlayerStatus`

**Request:**
```json
{
  "player_id": "string (GUID)",
  "new_status": "PLAYER_STATUS_RETIRED",
  "effective_from": { "year": 2024, "month": 11, "day": 4 }
}
```

**Response:** `{}`
