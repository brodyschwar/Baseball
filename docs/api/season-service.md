# Season Service API

**Proto:** [`protos/season/v1/season_service.proto`](../../../Baseball.Contracts/protos/season/v1/season_service.proto)
**gRPC package:** `baseball.season.v1`
**Local port (Docker):** `localhost:5066`

Owns the season-level view: the set of teams participating in a season and their league/division alignment (`TeamSeason`), plus the full schedule of games (`ScheduledGame`). Seasons are identified by a composite key `(league_id, year)` — there is no standalone GUID for a season.

The Season Service depends on League, Team, and Stadium services for validation at write time (cross-service gRPC calls inside command handlers). It stores their IDs as plain GUID references — no FK joins across service boundaries.

---

## Enums

### `GameType`

| Proto name | int | Description |
|---|---|---|
| `GAME_TYPE_UNSPECIFIED` | 0 | Sentinel |
| `GAME_TYPE_SPRING_TRAINING` | 1 | Pre-season exhibition |
| `GAME_TYPE_REGULAR_SEASON` | 2 | 162-game regular season |
| `GAME_TYPE_WILD_CARD` | 3 | Wild card round |
| `GAME_TYPE_DIVISION_SERIES` | 4 | Division Series (ALDS/NLDS) |
| `GAME_TYPE_CHAMPIONSHIP_SERIES` | 5 | League Championship Series |
| `GAME_TYPE_WORLD_SERIES` | 6 | |
| `GAME_TYPE_ALL_STAR` | 7 | |

### `GameStatus`

| Proto name | int | Description |
|---|---|---|
| `GAME_STATUS_UNSPECIFIED` | 0 | Sentinel |
| `GAME_STATUS_SCHEDULED` | 1 | Game is on the schedule as planned |
| `GAME_STATUS_POSTPONED` | 2 | Postponed — to be rescheduled |
| `GAME_STATUS_CANCELLED` | 3 | Cancelled — will not be replayed |

---

## Shared types

### `TeamSeason`

A team's enrollment in a season, capturing division/conference alignment for that year.

```json
{
  "team_id": "string (GUID)",
  "league_id": "string (GUID)",
  "year": 2024,
  "division_id": "string (GUID)",
  "conference_id": "string (GUID)"
}
```

### `ScheduledGame`
```json
{
  "scheduled_game_id": "string (GUID)",
  "league_id": "string (GUID)",
  "year": 2024,
  "home_team_id": "string (GUID)",
  "away_team_id": "string (GUID)",
  "stadium_id": "string (GUID)",
  "scheduled_at": "2024-04-05T18:05:00Z",
  "game_type": "GAME_TYPE_REGULAR_SEASON",
  "status": "GAME_STATUS_SCHEDULED"
}
```
`scheduled_at` is an RFC 3339 timestamp string.

### `Season`

Season metadata and team alignment. Does **not** include the game schedule — call `GetSeasonSchedule` separately. Loading ~2,400 games on every team-alignment read is impractical.

```json
{
  "league_id": "string (GUID)",
  "year": 2024,
  "team_seasons": [ /* TeamSeason[] */ ]
}
```

---

## Queries

gRPC service: `baseball.season.v1.SeasonQueryService`

---

### `GetSeason`

Returns season metadata and all `TeamSeason` records (team-to-division alignment). Does **not** include the game schedule.

**gRPC method:** `/baseball.season.v1.SeasonQueryService/GetSeason`

**Request:**
```json
{
  "league_id": "string (GUID)",
  "year": 2024
}
```

**Response:**
```json
{ "season": { /* Season */ } }
```

---

### `GetSeasonSchedule`

Returns all `ScheduledGame` records for a season. `game_type_filter` narrows by type; `GAME_TYPE_UNSPECIFIED` returns all types.

**gRPC method:** `/baseball.season.v1.SeasonQueryService/GetSeasonSchedule`

**Request:**
```json
{
  "league_id": "string (GUID)",
  "year": 2024,
  "game_type_filter": "GAME_TYPE_REGULAR_SEASON"
}
```

**Response:**
```json
{ "games": [ /* ScheduledGame[] */ ] }
```

---

### `GetTeamSeason`

Returns a single team's division/conference assignment for the season plus their full game slate (home and away).

**gRPC method:** `/baseball.season.v1.SeasonQueryService/GetTeamSeason`

**Request:**
```json
{
  "team_id": "string (GUID)",
  "league_id": "string (GUID)",
  "year": 2024
}
```

**Response:**
```json
{
  "team_season": { /* TeamSeason */ },
  "games": [ /* ScheduledGame[] — all home + away games */ ]
}
```

---

### `GetTeamSchedule`

Returns a team's games (home + away) for a season. `game_type_filter` narrows by type; `GAME_TYPE_UNSPECIFIED` returns all types.

**gRPC method:** `/baseball.season.v1.SeasonQueryService/GetTeamSchedule`

**Request:**
```json
{
  "team_id": "string (GUID)",
  "league_id": "string (GUID)",
  "year": 2024,
  "game_type_filter": "GAME_TYPE_UNSPECIFIED"
}
```

**Response:**
```json
{ "games": [ /* ScheduledGame[] */ ] }
```

---

### `GetScheduledGame`

Single game lookup.

**gRPC method:** `/baseball.season.v1.SeasonQueryService/GetScheduledGame`

**Request:**
```json
{ "scheduled_game_id": "string (GUID)" }
```

**Response:**
```json
{ "game": { /* ScheduledGame */ } }
```

---

### `GetGamesOnDate`

Returns all games scheduled on a specific calendar date for a league-season.

**gRPC method:** `/baseball.season.v1.SeasonQueryService/GetGamesOnDate`

**Request:**
```json
{
  "league_id": "string (GUID)",
  "year": 2024,
  "date": { "year": 2024, "month": 7, "day": 4 }
}
```

**Response:**
```json
{ "games": [ /* ScheduledGame[] */ ] }
```

---

### `GetMostRecentSeason`

Returns the highest year in seasons where at least one game exists for the given league. `found: false` when no seasons exist.

**gRPC method:** `/baseball.season.v1.SeasonQueryService/GetMostRecentSeason`

**Request:**
```json
{ "league_id": "string (GUID)" }
```

**Response:**
```json
{
  "year": 2024,
  "found": true
}
```

---

## Commands

gRPC service: `baseball.season.v1.SeasonCommandService`

All commands require authentication. Write commands perform cross-service validation:

- `CreateSeason` — validates the league exists via LeagueService
- `AddTeamToSeason` — validates the team exists via TeamService; validates the division is active in this league on the season's opening day via LeagueService
- `ScheduleGame` — validates the stadium was active on the game date via StadiumService

---

### `CreateSeason`

Creates a new season for a league-year pair. Fails with `INVALID_ARGUMENT` if the league does not exist. Fails with `ALREADY_EXISTS` if the season already exists.

**gRPC method:** `/baseball.season.v1.SeasonCommandService/CreateSeason`

**Request:**
```json
{
  "league_id": "string (GUID)",
  "year": 2024
}
```

**Response:** `{}`

---

### `AddTeamToSeason`

Enrolls a team in a season with a division assignment. Both the team and the division must exist. The division must belong to the correct league.

**gRPC method:** `/baseball.season.v1.SeasonCommandService/AddTeamToSeason`

**Request:**
```json
{
  "league_id": "string (GUID)",
  "year": 2024,
  "team_id": "string (GUID)",
  "division_id": "string (GUID)"
}
```
`conference_id` is derived server-side from the division lookup.

**Response:** `{}`

---

### `RemoveTeamFromSeason`

Removes a team's enrollment. Fails with `INVALID_ARGUMENT` if the team has any scheduled games in this season (games must be cancelled first).

**gRPC method:** `/baseball.season.v1.SeasonCommandService/RemoveTeamFromSeason`

**Request:**
```json
{
  "league_id": "string (GUID)",
  "year": 2024,
  "team_id": "string (GUID)"
}
```

**Response:** `{}`

---

### `ScheduleGame`

Creates a new scheduled game slot. Both teams must already be enrolled in the season via `AddTeamToSeason`. Home and away teams must be different. The stadium must have been active on the `scheduled_at` date. Returns the server-generated `scheduled_game_id`.

**gRPC method:** `/baseball.season.v1.SeasonCommandService/ScheduleGame`

**Request:**
```json
{
  "league_id": "string (GUID)",
  "year": 2024,
  "home_team_id": "string (GUID)",
  "away_team_id": "string (GUID)",
  "stadium_id": "string (GUID)",
  "scheduled_at": "2024-04-05T18:05:00Z",
  "game_type": "GAME_TYPE_REGULAR_SEASON"
}
```

**Response:**
```json
{ "scheduled_game_id": "string (GUID)" }
```

---

### `RescheduleGame`

Updates the date/time of an existing scheduled game.

**gRPC method:** `/baseball.season.v1.SeasonCommandService/RescheduleGame`

**Request:**
```json
{
  "scheduled_game_id": "string (GUID)",
  "new_scheduled_at": "2024-04-08T13:05:00Z"
}
```

**Response:** `{}`

---

### `CancelGame`

Marks a game as `GAME_STATUS_CANCELLED` — it will not be replayed.

**gRPC method:** `/baseball.season.v1.SeasonCommandService/CancelGame`

**Request:**
```json
{ "scheduled_game_id": "string (GUID)" }
```

**Response:** `{}`

---

### `PostponeGame`

Marks a game as `GAME_STATUS_POSTPONED` — it is to be rescheduled. Use `RescheduleGame` to assign a new date/time once known.

**gRPC method:** `/baseball.season.v1.SeasonCommandService/PostponeGame`

**Request:**
```json
{ "scheduled_game_id": "string (GUID)" }
```

**Response:** `{}`
