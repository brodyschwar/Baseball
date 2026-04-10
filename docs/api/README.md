# Baseball API Reference

This directory documents the API surface for each Baseball reference-data service. It is the primary context document for frontend agents building against these services.

Each service exposes a **single port** that serves both:
- **Native gRPC** (HTTP/2, binary protobuf) — use a generated gRPC client
- **HTTP/JSON transcoding** — plain REST/JSON on the same port, enabled via `google.api.http` annotations and `Microsoft.AspNetCore.Grpc.JsonTranscoding`

No gateway or proxy is required. Both protocols share the same port.

---

## Services

| Service | Local port (Docker) | Proto file | Detail |
|---|---|---|---|
| Player | `localhost:5062` | [`protos/player/v1/player_service.proto`](../../../Baseball.Contracts/protos/player/v1/player_service.proto) | [player-service.md](./player-service.md) |
| Team | `localhost:5063` | [`protos/team/v1/team_service.proto`](../../../Baseball.Contracts/protos/team/v1/team_service.proto) | [team-service.md](./team-service.md) |
| Stadium | `localhost:5064` | [`protos/stadium/v1/stadium_service.proto`](../../../Baseball.Contracts/protos/stadium/v1/stadium_service.proto) | [stadium-service.md](./stadium-service.md) |
| League | `localhost:5065` | [`protos/league/v1/league_service.proto`](../../../Baseball.Contracts/protos/league/v1/league_service.proto) | [league-service.md](./league-service.md) |
| Season | `localhost:5066` | [`protos/season/v1/season_service.proto`](../../../Baseball.Contracts/protos/season/v1/season_service.proto) | [season-service.md](./season-service.md) |

Proto files live in the companion repository at `/Users/brodyschwartz/RiderProjects/Baseball.Contracts/`.

---

## Calling via HTTP/JSON

Set `Content-Type: application/json` and `Accept: application/json`. The base URL for every service is `http://localhost:<port>`.

Example:

```
GET http://localhost:5062/api/v1/players/3fa85f64-5717-4562-b3fc-2c963f66afa6
Accept: application/json
```

---

## Calling via gRPC

gRPC method names follow the pattern:

```
/<proto-package>.<ServiceName>/<MethodName>
```

Example for player lookup:

```
/baseball.player.v1.PlayerQueryService/GetPlayerById
```

Each service has two gRPC services: a **QueryService** (reads) and a **CommandService** (writes).

---

## Common conventions

### The `Date` type

All date-only fields use a shared `Date` message — **not** an ISO-8601 string. Month and day are 1-based.

**In a JSON body:**
```json
{ "year": 2024, "month": 4, "day": 5 }
```

**As HTTP query parameters** (nested message fields use dot notation):
```
?date.year=2024&date.month=4&date.day=5
```

For year-only hints (e.g. `date_of_birth_hint`), send `month: 0, day: 0` in JSON or omit the month/day query params.

### Timestamps

`google.protobuf.Timestamp` fields (e.g. `scheduled_at`) are RFC 3339 strings in JSON:

```
"2024-04-05T18:05:00Z"
```

### IDs

All entity IDs are GUIDs serialized as lowercase strings:

```
"3fa85f64-5717-4562-b3fc-2c963f66afa6"
```

### Enums

Always send the **proto string name**, including the full prefix. Never send the integer.

```
"PLAYER_STATUS_ACTIVE"       ✓
1                            ✗
"ACTIVE"                     ✗
```

In HTTP path variables (e.g. `DELETE .../external-ids/{source}`), use the proto name string or the integer — both are accepted by the transcoder.

`*_UNSPECIFIED = 0` is the zero/absent sentinel. Do not send it for real values.

### Repeated fields as query parameters

Repeated proto fields bind as repeated query parameters with the same key:

```
GET /api/v1/players/batch?player_ids=<guid1>&player_ids=<guid2>&player_ids=<guid3>
```

### Optional and nullable fields

- Proto3 scalar fields that are absent default to their zero value (empty string, 0, false).
- `google.protobuf.StringValue` / `google.protobuf.Int32Value` wrapper fields: absent from JSON when not set.
- On update operations, omitting a field means "no change". Use `clear_X: true` to explicitly null a value.
- `effective_to` on temporal period types: absent means the period is still open (current).

### Error codes

| gRPC status | HTTP status | Meaning |
|---|---|---|
| `NOT_FOUND` | 404 | Entity with given ID does not exist |
| `ALREADY_EXISTS` | 409 | Conflict — duplicate external ID, alias, etc. |
| `INVALID_ARGUMENT` | 400 | Validation failure — missing required field, bad format, business rule violation |
| `PERMISSION_DENIED` | 403 | Write command called without a valid auth token |
| `INTERNAL` | 500 | Unexpected server error |
