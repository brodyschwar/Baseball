---
name: Service port assignments
description: gRPC (HTTP/2) and REST/transcoding (HTTP/1) port pairs for all five reference services
type: project
---

Each service listens on two ports: gRPC (HTTP/2 only) and REST/JSON-transcoding (HTTP/1 only).

| Service | gRPC port | REST port |
|---|---|---|
| LeagueService | 5100 | 5101 |
| PlayerService | 5200 | 5201 |
| TeamService | 5300 | 5301 |
| StadiumService | 5400 | 5401 |
| SeasonService | 5500 | 5501 |

**Why:** Dual-endpoint pattern required for gRPC-JSON transcoding — see feedback_grpc_http_dual_endpoint.md.

**How to apply:** Cross-service gRPC callers (e.g., SeasonService's `ServiceEndpoints`) must reference the **gRPC port** (5100/5300/5400). REST clients (curl, test tools, browsers) use the **REST port** (x101/x201/etc.).

SeasonService `ServiceEndpoints` in appsettings.json: League=5100, Team=5300, Stadium=5400.
