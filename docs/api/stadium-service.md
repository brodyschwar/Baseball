# Stadium Service API

**Proto:** [`protos/stadium/v1/stadium_service.proto`](../../../Baseball.Contracts/protos/stadium/v1/stadium_service.proto)
**gRPC package:** `baseball.stadium.v1`
**gRPC port (Docker):** `localhost:5400`
**REST / JSON transcoding port (Docker):** `localhost:5401`

Owns canonical stadium identity and physical characteristics: location, roof type, field orientation, playing surface, outfield dimensions, elevation, and operational lifespan. Physical attributes are the primary value — this service exists largely to feed park-factor and environment-aware prediction features.

---

## Enums

### `StadiumType`

| Proto name | int | Description |
|---|---|---|
| `STADIUM_TYPE_UNSPECIFIED` | 0 | Sentinel |
| `STADIUM_TYPE_OPEN_AIR` | 1 | No roof |
| `STADIUM_TYPE_FIXED_ROOF` | 2 | Permanently covered |
| `STADIUM_TYPE_RETRACTABLE_ROOF` | 3 | Roof opens/closes |

### `StadiumOrientation`

The compass direction a batter faces when standing at home plate. Relevant for sun/shadow and wind-direction modeling.

| Proto name | int |
|---|---|
| `STADIUM_ORIENTATION_UNSPECIFIED` | 0 |
| `STADIUM_ORIENTATION_N` | 1 |
| `STADIUM_ORIENTATION_NE` | 2 |
| `STADIUM_ORIENTATION_E` | 3 |
| `STADIUM_ORIENTATION_SE` | 4 |
| `STADIUM_ORIENTATION_S` | 5 |
| `STADIUM_ORIENTATION_SW` | 6 |
| `STADIUM_ORIENTATION_W` | 7 |
| `STADIUM_ORIENTATION_NW` | 8 |

### `PlayingSurfaceType`

| Proto name | int |
|---|---|
| `PLAYING_SURFACE_TYPE_UNSPECIFIED` | 0 |
| `PLAYING_SURFACE_TYPE_NATURAL_GRASS` | 1 |
| `PLAYING_SURFACE_TYPE_ARTIFICIAL_TURF` | 2 |
| `PLAYING_SURFACE_TYPE_HYBRID` | 3 |

### `StadiumExternalIdSource`

| Proto name | int |
|---|---|
| `STADIUM_EXTERNAL_ID_SOURCE_UNSPECIFIED` | 0 |
| `STADIUM_EXTERNAL_ID_SOURCE_MLB_STATS_API` | 1 |
| `STADIUM_EXTERNAL_ID_SOURCE_RETROSHEET` | 2 |

---

## Shared types

### `Location`
```json
{
  "city": "string",
  "state": "string",
  "country": "string"
}
```
`state` is optional — null for international parks.

### `FieldDimensions`

Outfield distances in feet from home plate. `left_center` and `right_center` are optional — many historical parks have no recorded intermediate dimensions; a value of `0` means not recorded.

```json
{
  "left_field": 335,
  "left_center": 368,
  "center": 400,
  "right_center": 373,
  "right_field": 320
}
```

### `StadiumExternalId`
```json
{
  "source": "STADIUM_EXTERNAL_ID_SOURCE_MLB_STATS_API",
  "value": "string"
}
```

### `Stadium` (full aggregate)
```json
{
  "stadium_id": "string (GUID)",
  "name": "Nationals Park",
  "location": { "city": "Washington", "state": "DC", "country": "USA" },
  "opened_on": { "year": 2008, "month": 3, "day": 30 },
  "closed_on": { "year": 2099, "month": 1, "day": 1 },
  "type": "STADIUM_TYPE_OPEN_AIR",
  "orientation": "STADIUM_ORIENTATION_E",
  "playing_surface": "PLAYING_SURFACE_TYPE_NATURAL_GRASS",
  "elevation": 1,
  "capacity": 41339,
  "dimensions": {
    "left_field": 336,
    "left_center": 377,
    "center": 402,
    "right_center": 370,
    "right_field": 335
  },
  "external_ids": [ /* StadiumExternalId[] */ ]
}
```
`closed_on` is absent when the stadium is still active. `capacity` is absent when not recorded. `dimensions` is absent when not recorded. `type`, `playing_surface`, `capacity`, and `dimensions` reflect the **currently-open attribute period**.

> **Note:** `capacity` is a `google.protobuf.Int32Value` wrapper field — it appears as a plain number in JSON when set, or is absent entirely when not set.

### `StadiumSummary` (lightweight)
```json
{
  "stadium_id": "string (GUID)",
  "name": "string",
  "location": { /* Location */ },
  "opened_on": { /* Date */ },
  "closed_on": { /* Date */ },
  "type": "STADIUM_TYPE_OPEN_AIR"
}
```
`closed_on` absent = still active.

### `StadiumAttributes`

Physical-only projection — excludes identity/lifecycle fields. Used by `GetStadiumAttributesOn`.

```json
{
  "name": "string",
  "location": { /* Location */ },
  "type": "STADIUM_TYPE_OPEN_AIR",
  "orientation": "STADIUM_ORIENTATION_NE",
  "playing_surface": "PLAYING_SURFACE_TYPE_NATURAL_GRASS",
  "elevation": 5280,
  "capacity": 50144,
  "dimensions": { /* FieldDimensions */ }
}
```

### `StadiumAttributePeriod`

A single physical-attribute interval `[effective_from, effective_to)`. `effective_to` is absent when this is the currently-open period. Used by `GetStadiumAttributePeriods`.

```json
{
  "period_id": "string (GUID)",
  "effective_from": { "year": 1912, "month": 4, "day": 20 },
  "effective_to": { "year": 1967, "month": 4, "day": 11 },
  "playing_surface": "PLAYING_SURFACE_TYPE_NATURAL_GRASS",
  "type": "STADIUM_TYPE_OPEN_AIR",
  "capacity": 37755,
  "dimensions": { /* FieldDimensions */ }
}
```
`effective_to` absent = currently-open period. `capacity` and `dimensions` absent when not recorded.

---

## Queries

gRPC service: `baseball.stadium.v1.StadiumQueryService`

---

### `GetStadiumById`

Returns the full stadium aggregate.

**gRPC:** `/baseball.stadium.v1.StadiumQueryService/GetStadiumById`
**HTTP:** `GET /api/v1/stadiums/{stadium_id}`

**Request:**
```json
{ "stadium_id": "string (GUID)" }
```

**Response:**
```json
{ "stadium": { /* Stadium */ } }
```

---

### `GetStadiumsByIds`

Batch hydration for Season Service resolving multiple stadiums in a schedule.

**gRPC:** `/baseball.stadium.v1.StadiumQueryService/GetStadiumsByIds`
**HTTP:** `GET /api/v1/stadiums/batch?stadium_ids=<guid>&stadium_ids=<guid>`

**Request:**
```json
{ "stadium_ids": ["string (GUID)", "..."] }
```

**Response:**
```json
{ "stadiums": [ /* Stadium[] */ ] }
```

---

### `GetStadiumByExternalId`

Identity resolution. Returns the `stadium_id` GUID only — not the full aggregate.

**gRPC:** `/baseball.stadium.v1.StadiumQueryService/GetStadiumByExternalId`
**HTTP:** `GET /api/v1/stadiums/by-external-id?source=<enum>&value=<string>`

**Request:**
```json
{
  "source": "STADIUM_EXTERNAL_ID_SOURCE_MLB_STATS_API",
  "value": "3309"
}
```

**Response:**
```json
{ "stadium_id": "string (GUID)" }
```

---

### `WasStadiumActiveOn`

**Hot path for Season Service validation.** Returns a boolean — does not load the full aggregate. A stadium is active if the date is `>= opened_on` and `< closed_on` (or `closed_on` is absent).

**gRPC:** `/baseball.stadium.v1.StadiumQueryService/WasStadiumActiveOn`
**HTTP:** `GET /api/v1/stadiums/{stadium_id}/active-on?date.year=<int>&date.month=<int>&date.day=<int>`

**Request:**
```json
{
  "stadium_id": "string (GUID)",
  "date": { "year": 2024, "month": 4, "day": 5 }
}
```

**Response:**
```json
{ "was_active": true }
```

---

### `GetAllStadiums`

Summary list. Defaults to active-only; set `include_closed_stadiums: true` to include closed parks.

**gRPC:** `/baseball.stadium.v1.StadiumQueryService/GetAllStadiums`
**HTTP:** `GET /api/v1/stadiums?include_closed_stadiums=<bool>`

**Request:**
```json
{ "include_closed_stadiums": false }
```

**Response:**
```json
{ "stadiums": [ /* StadiumSummary[] */ ] }
```

---

### `GetStadiumAttributesOn`

Returns the stadium's physical attributes for the attribute period that contains the given date. Returns `NOT_FOUND` if the stadium did not exist or was not active on that date (i.e. `date < opened_on` or `date >= closed_on`), or if no attribute period covers the date.

**gRPC:** `/baseball.stadium.v1.StadiumQueryService/GetStadiumAttributesOn`
**HTTP:** `GET /api/v1/stadiums/{stadium_id}/attributes-on?date.year=<int>&date.month=<int>&date.day=<int>`

**Request:**
```json
{
  "stadium_id": "string (GUID)",
  "date": { "year": 2024, "month": 4, "day": 5 }
}
```

**Response:**
```json
{ "attributes": { /* StadiumAttributes */ } }
```

---

### `GetStadiumAttributePeriods`

Returns all historical attribute periods for a stadium, ordered by `effective_from`. The currently-open period has no `effective_to`. Useful for backfill, auditing, and understanding the complete physical history of a park.

**gRPC:** `/baseball.stadium.v1.StadiumQueryService/GetStadiumAttributePeriods`
**HTTP:** `GET /api/v1/stadiums/{stadium_id}/attribute-periods`

**Request:**
```json
{ "stadium_id": "string (GUID)" }
```

**Response:**
```json
{ "periods": [ /* StadiumAttributePeriod[] */ ] }
```

---

## Commands

gRPC service: `baseball.stadium.v1.StadiumCommandService`

---

### `RegisterStadium`

Creates a new stadium. Returns the server-generated `stadium_id`. Seeds all provided `StadiumAttributesPeriod` entries at registration time. Immutable fields (`location`, `opened_on`, `orientation`, `elevation`) cannot be changed after registration. Physical attributes (`type`, `playing_surface`, `capacity`, `dimensions`) within any period are mutable going forward via `RecordStadiumAttributeChange`.

**gRPC:** `/baseball.stadium.v1.StadiumCommandService/RegisterStadium`
**HTTP:** `POST /api/v1/stadiums`

**Request body:**
```json
{
  "name": "Coors Field",
  "location": { "city": "Denver", "state": "CO", "country": "USA" },
  "opened_on": { "year": 1995, "month": 4, "day": 26 },
  "orientation": "STADIUM_ORIENTATION_NE",
  "elevation": 5280,
  "attribute_periods": [
    {
      "effective_from": { "year": 1995, "month": 4, "day": 26 },
      "type": "STADIUM_TYPE_OPEN_AIR",
      "playing_surface": "PLAYING_SURFACE_TYPE_NATURAL_GRASS",
      "capacity": 50144,
      "dimensions": {
        "left_field": 347,
        "left_center": 390,
        "center": 415,
        "right_center": 375,
        "right_field": 350
      }
    }
  ],
  "initial_external_ids": [
    { "source": "STADIUM_EXTERNAL_ID_SOURCE_MLB_STATS_API", "value": "19" }
  ]
}
```
`attribute_periods` must contain at least one entry; the first entry's `effective_from` must equal `opened_on`; entries must be strictly ascending by `effective_from`. Within each period, `capacity` and `dimensions` are optional. `initial_external_ids` is optional.

**Response:**
```json
{ "stadium_id": "string (GUID)" }
```

---

### `UpdateStadiumAttributes`

Renames a stadium. `name` uses `google.protobuf.StringValue` — absent in JSON means no change. At least one field must be provided.

> **Note:** Physical attribute changes (surface, roof type, capacity, dimensions) are tracked as temporal periods — use `RecordStadiumAttributeChange` instead.

**gRPC:** `/baseball.stadium.v1.StadiumCommandService/UpdateStadiumAttributes`
**HTTP:** `PATCH /api/v1/stadiums/{stadium_id}`

**Request body:**
```json
{
  "stadium_id": "string (GUID)",
  "name": "string"
}
```

**Response:** `{}`

---

### `RecordStadiumAttributeChange`

Opens a new physical-attribute period starting at `effective_from`, closing the previous open period. Used to record surface renovations, roof additions, capacity changes, or fence moves with historical accuracy.

`effective_from` must be strictly after the current open period's `effective_from`, at or after `opened_on`, and (if the stadium is closed) before `closed_on`.

**gRPC:** `/baseball.stadium.v1.StadiumCommandService/RecordStadiumAttributeChange`
**HTTP:** `POST /api/v1/stadiums/{stadium_id}/attribute-periods`

**Request body:**
```json
{
  "stadium_id": "string (GUID)",
  "effective_from": { "year": 1995, "month": 4, "day": 10 },
  "playing_surface": "PLAYING_SURFACE_TYPE_NATURAL_GRASS",
  "type": "STADIUM_TYPE_OPEN_AIR",
  "capacity": 36108,
  "dimensions": {
    "left_field": 347,
    "center": 415,
    "right_field": 350
  }
}
```
`capacity` and `dimensions` are optional. `playing_surface` and `type` are required.

**Response:** `{}`

---

### `CloseStadium`

Marks a stadium as closed. `closed_on` must be after `opened_on`.

**gRPC:** `/baseball.stadium.v1.StadiumCommandService/CloseStadium`
**HTTP:** `POST /api/v1/stadiums/{stadium_id}/close`

**Request body:**
```json
{
  "stadium_id": "string (GUID)",
  "closed_on": { "year": 2024, "month": 10, "day": 1 }
}
```

**Response:** `{}`

---

### `AssignStadiumExternalId`

Attaches an external system ID. One ID per source; returns `ALREADY_EXISTS` if the source is already mapped to a different value on any stadium. Idempotent on exact `(source, value)` match.

**gRPC:** `/baseball.stadium.v1.StadiumCommandService/AssignStadiumExternalId`
**HTTP:** `POST /api/v1/stadiums/{stadium_id}/external-ids`

**Request body:**
```json
{
  "stadium_id": "string (GUID)",
  "source": "STADIUM_EXTERNAL_ID_SOURCE_RETROSHEET",
  "value": "DEN02"
}
```

**Response:** `{}`

---

### `RemoveStadiumExternalId`

**gRPC:** `/baseball.stadium.v1.StadiumCommandService/RemoveStadiumExternalId`
**HTTP:** `DELETE /api/v1/stadiums/{stadium_id}/external-ids/{source}`

The `{source}` path segment accepts the proto enum name (e.g. `STADIUM_EXTERNAL_ID_SOURCE_RETROSHEET`) or its integer value.

**Response:** `{}`
