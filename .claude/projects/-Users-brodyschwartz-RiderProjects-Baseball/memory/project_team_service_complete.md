---
name: TeamService fully scaffolded
description: TeamService is fully built across all 6 phases (Domain, Contracts, Infrastructure, Application, Presentation, Migrations+Docker)
type: project
---

TeamService is complete as of 2026-04-08. All phases done:

- **Phase 1 (Domain):** Team aggregate with TemporalIdentityPeriod pattern, TeamAlias, TeamExternalId value objects, 7 domain events with OutboxEventTypeAttribute discriminators.
- **Phase 2 (Contracts):** Baseball.Contracts.Team v0.1.0 published to GitHub Packages. Proto at `Baseball.Contracts/protos/team/v1/team_service.proto`.
- **Phase 3 (Infrastructure):** EF Core persistence, TeamMapper, TeamRehydrator, TeamRepository (SynchronizedRepository pattern), UnitOfWork, outbox pipeline with TeamOutboxRouteRegistry (7 routes to `ref.baseball.teams`), TeamAliasFuzzyQuery (pg_trgm), FindTeamByExternalId and ResolveTeamByName infrastructure queries.
- **Phase 4 (Application + Presentation):** 7 command handlers, 6 gRPC query handlers (GetTeamById, GetTeamsByIds, GetTeamByExternalId, GetTeamIdentityOn, ResolveTeamByName, GetAllTeams), TeamCommandGrpcService, TeamQueryGrpcService, 13 validators, 3 translators, ExceptionMappingInterceptor, DI wiring, Program.cs.
- **Phase 5 (Outbox):** TeamOutboxEventMapper maps 7 domain events to contract records.
- **Phase 6 (Migrations + Docker):** EF migration `20260408223313_InitialSchema` with GIN trgm index added via raw SQL. Dockerfile at `TeamService/Dockerfile`. `docker-compose.yml` has `team-service` block on port 5063.

**Why:** Part of Wave 1A (no inter-service dependencies). PlayerService is the canonical reference implementation.

**How to apply:** TeamService is structurally complete. Next Wave 1A services are LeagueService and StadiumService. Wave 1B is SeasonService (depends on all Wave 1A).

Database: `baseball_teams` (separate from `baseball_players`). Port: 5063 in docker-compose.
