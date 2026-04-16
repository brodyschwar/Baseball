# Season Service API

**Proto:** [`protos/season/v1/season_service.proto`](../../../Baseball.Contracts/protos/season/v1/season_service.proto)
**gRPC package:** `baseball.season.v1`
**Local port (Docker):** `localhost:5066`

Owns the season-level view: the set of teams participating in a season and their league/division alignment (`TeamSeason`), plus the full schedule of games (`ScheduledGame`). Seasons are identified by a composite key `(league_id, year)` — there is no standalone GUID for a season. This composite key appears as path segments in all season-scoped HTTP URLs.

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

### `SeasonSummary`

Lightweight season summary returned by `ListSeasonsByLeague`. Does not embed team or game lists.

```json
{
  "league_id": "string (GUID)",
  "year": 2024,
  "team_count": 30
}
```

---

## Queries

gRPC service: `baseball.season.v1.SeasonQueryService`

---

### `GetSeason`

Returns season metadata and all `TeamSeason` records (team-to-division alignment). Does **not** include the game schedule.

**gRPC:** `/baseball.season.v1.SeasonQueryService/GetSeason`
**HTTP:** `GET /api/v1/seasons/{league_id}/{year}`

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

**gRPC:** `/baseball.season.v1.SeasonQueryService/GetSeasonSchedule`
**HTTP:** `GET /api/v1/seasons/{league_id}/{year}/schedule?game_type_filter=<enum>`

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

**gRPC:** `/baseball.season.v1.SeasonQueryService/GetTeamSeason`
**HTTP:** `GET /api/v1/seasons/{league_id}/{year}/teams/{team_id}`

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

**gRPC:** `/baseball.season.v1.SeasonQueryService/GetTeamSchedule`
**HTTP:** `GET /api/v1/seasons/{league_id}/{year}/teams/{team_id}/schedule?game_type_filter=<enum>`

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

Single game lookup. Lives at a top-level path because callers hold a `scheduled_game_id` without knowing the parent season.

**gRPC:** `/baseball.season.v1.SeasonQueryService/GetScheduledGame`
**HTTP:** `GET /api/v1/games/{scheduled_game_id}`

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

**gRPC:** `/baseball.season.v1.SeasonQueryService/GetGamesOnDate`
**HTTP:** `GET /api/v1/seasons/{league_id}/{year}/games-on-date?date.year=<int>&date.month=<int>&date.day=<int>`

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

Returns the highest year in which a season exists for the given league, regardless of whether any games are scheduled. `found: false` when no seasons exist for the league.

**gRPC:** `/baseball.season.v1.SeasonQueryService/GetMostRecentSeason`
**HTTP:** `GET /api/v1/seasons/{league_id}/most-recent`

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

### `ListSeasonsByLeague`

Returns all seasons for a league as lightweight `SeasonSummary` objects. Ordered by year ascending. Intended for frontend use — the bounded result set (≤ ~150 seasons) makes pagination unnecessary.

**gRPC:** `/baseball.season.v1.SeasonQueryService/ListSeasonsByLeague`
**HTTP:** `GET /api/v1/seasons/{league_id}`

**Request:**
```json
{ "league_id": "string (GUID)" }
```

**Response:**
```json
{
  "seasons": [
    { "league_id": "string (GUID)", "year": 2022, "team_count": 30 },
    { "league_id": "string (GUID)", "year": 2023, "team_count": 30 }
  ]
}
```

**Validation:** `league_id` must be a non-empty valid GUID.

**Notes:** Returns an empty list when no seasons exist for the league — never `NOT_FOUND`.

---

## Commands

gRPC service: `baseball.season.v1.SeasonCommandService`

All commands require authentication. Write commands perform cross-service validation:

- `CreateSeason` — validates the league exists via LeagueService
- `AddTeamToSeason` — validates the team exists via TeamService; validates the division is active in this league via LeagueService
- `ScheduleGame` / `RescheduleGame` — validates the stadium was active on the game date via StadiumService

---

### `CreateSeason`

Creates a new season for a league-year pair. Fails with `INVALID_ARGUMENT` if the league does not exist. Fails with `ALREADY_EXISTS` if the season already exists.

**gRPC:** `/baseball.season.v1.SeasonCommandService/CreateSeason`
**HTTP:** `POST /api/v1/seasons`

**Request body:**
```json
{
  "league_id": "string (GUID)",
  "year": 2024
}
```

**Response:** `{}`

---

### `AddTeamToSeason`

Enrolls a team in a season with a division assignment. Both the team and the division must exist. The division must belong to the correct league. `conference_id` is derived server-side from the division lookup.

**gRPC:** `/baseball.season.v1.SeasonCommandService/AddTeamToSeason`
**HTTP:** `POST /api/v1/seasons/{league_id}/{year}/teams`

**Request body:**
```json
{
  "league_id": "string (GUID)",
  "year": 2024,
  "team_id": "string (GUID)",
  "division_id": "string (GUID)"
}
```

**Response:** `{}`

---

### `RemoveTeamFromSeason`

Removes a team's enrollment. Fails with `INVALID_ARGUMENT` if the team has any scheduled (non-cancelled) games in this season — cancel those games first.

**gRPC:** `/baseball.season.v1.SeasonCommandService/RemoveTeamFromSeason`
**HTTP:** `DELETE /api/v1/seasons/{league_id}/{year}/teams/{team_id}`

**Response:** `{}`

---

### `ScheduleGame`

Creates a new scheduled game slot. Both teams must already be enrolled in the season via `AddTeamToSeason`. Home and away teams must be different. The stadium must have been active on the `scheduled_at` date. Returns the server-generated `scheduled_game_id`.

**gRPC:** `/baseball.season.v1.SeasonCommandService/ScheduleGame`
**HTTP:** `POST /api/v1/seasons/{league_id}/{year}/games`

**Request body:**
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

Updates the date/time of an existing scheduled game. Validates the stadium is active on the new date.

**gRPC:** `/baseball.season.v1.SeasonCommandService/RescheduleGame`
**HTTP:** `POST /api/v1/games/{scheduled_game_id}/reschedule`

**Request body:**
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

**gRPC:** `/baseball.season.v1.SeasonCommandService/CancelGame`
**HTTP:** `POST /api/v1/games/{scheduled_game_id}/cancel`

No request body needed — `scheduled_game_id` is the entire payload and lives in the path.

**Response:** `{}`

---

### `PostponeGame`

Marks a game as `GAME_STATUS_POSTPONED` — it is to be rescheduled. Use `RescheduleGame` to assign a new date/time once known.

**gRPC:** `/baseball.season.v1.SeasonCommandService/PostponeGame`
**HTTP:** `POST /api/v1/games/{scheduled_game_id}/postpone`

No request body needed — `scheduled_game_id` is the entire payload and lives in the path.

**Response:** `{}`
