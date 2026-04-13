# Memory Index

- [TeamService fully scaffolded](project_team_service_complete.md) — All 6 phases done as of 2026-04-08; DB baseball_teams, next is LeagueService or StadiumService
- [Service port assignments](project_service_ports.md) — gRPC/REST port pairs: League 5100/5101, Player 5200/5201, Team 5300/5301, Stadium 5400/5401, Season 5500/5501
- [Kestrel dual-endpoint for gRPC + REST](feedback_grpc_http_dual_endpoint.md) — Http2-only breaks REST transcoding; named Endpoints need `http://+:PORT` in docker-compose env vars, not `localhost`
- [PromoteAliasToPrimary invariant guard](feedback_promote_alias_invariant.md) — Mutation methods must self-enforce invariants; ValidateInvariants() only runs in constructor, not after saves
