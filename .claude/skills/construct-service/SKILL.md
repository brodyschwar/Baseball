---
name: construct-service
description: This skill should be used when the user asks to "construct a service", "build a new service", "scaffold a service", "implement a service from its CLAUDE.md", or says "/construct-service". Guides Claude through building a full Baseball reference-data microservice across six gated phases: domain layer, contracts/proto, infrastructure persistence, application + presentation, background workers, and EF migrations + Docker. Each phase ends with a user confirmation gate before proceeding.
version: 0.1.0
---

# Construct Service — Build Workflow

To build a new Baseball reference-data microservice end-to-end, follow these six gated phases. Each phase ends with a hard stop: do not begin the next phase until the user explicitly confirms.

## Core Principles

Before starting any phase, internalize these rules:

1. **Read before writing.** For every file type being created, read the equivalent file in `PlayerService/` first. PlayerService is the canonical reference implementation for all patterns in this repo.
2. **CLAUDE.md is authoritative.** Read both the root `CLAUDE.md` and the service's own `CLAUDE.md` before touching any code. The root CLAUDE.md defines architecture patterns; the service CLAUDE.md defines the domain model, commands, queries, and events for this specific service.
3. **Use parallel agents for reading.** When gathering context across multiple files (e.g., reading five PlayerService domain files), spawn parallel Explore agents. This is faster and keeps the main context focused.
4. **Phase gates are hard stops.** After completing each phase, present a summary of what was built, then ask the user to confirm before moving to the next phase. Do not assume implied consent.
5. **Tests are part of every phase.** Domain tests in Phase 1, persistence tests in Phase 3, handler tests in Phase 4, background worker tests in Phase 5. Tests are not optional or deferred.

---

## Phase 0 — Read and Orient (Always First)

Before writing a single line of code:

1. Read the root `/CLAUDE.md` (architecture patterns, conventions, stack).
2. Read the service's own `CLAUDE.md` (domain model, commands, queries, events, design notes). If none exists, ask the user to provide the spec.
3. Spawn a parallel Explore agent to map the `PlayerService/` directory tree and identify the file-for-file equivalents that will be created in the new service.
4. Confirm understanding: briefly summarize the new service's aggregate(s), commands, queries, and domain events back to the user before starting Phase 1.

---

## Phase 1 — Domain Layer

**Goal:** A compilable `{Service}/Domain/` layer with all aggregates, value objects, enums, events, and a passing test suite.

**Steps:**

1. Use the Agent tool (Explore subagent) to read `PlayerService/Domain/` in full: aggregates, value objects, enums, base classes, domain events.
2. Create `{Service}/Domain/` following the exact same structure. Key invariants to preserve:
   - Aggregates extend `AggregateRoot<TId>` with a private constructor and a nested `Builder`.
   - Strongly-typed IDs: `{Aggregate}Id` as a value object with `.New()` and `.From(Guid)`.
   - Composite IDs (e.g. `SeasonId(LeagueId, Year)`) are value objects with structural equality — no GUID.
   - All invariants enforced in the constructor / mutating methods, never by the caller. Invalid state throws `DomainException`.
   - Domain events are POCOs implementing `IDomainEvent`. Each carries `[OutboxEventTypeAttribute("service.event-name")]` matching the discriminator table in the service's CLAUDE.md.
3. Create `{Service}.Tests/` project. Add to the solution file.
4. Write comprehensive unit tests for:
   - Builder construction (valid and invalid inputs).
   - Each mutating method and its invariants.
   - Domain event emission after state-changing operations.
   - ValueObject equality semantics.
   - Temporal period logic if the service uses the Temporal Identity Period Pattern.

**STOP — present the created files and test results. Ask the user to confirm before beginning Phase 2.**

For detailed domain patterns, see `references/phase-guide.md`.

---

## Phase 2 — Contracts and API Protos

**Goal:** Proto file and C# event contracts committed in `Baseball.Contracts/`, package built and published, NuGet reference added to the new service.

**Steps:**

1. Navigate to `/Users/brodyschwartz/RiderProjects/Baseball.Contracts/`.
2. Read the existing `PlayerService.Contracts/` project and `protos/player/v1/player_service.proto` as structural references.
3. Create `protos/{service}/v1/{service}_service.proto` — one RPC per query and command (following the player proto as a template).
4. Create `{Service}Service.Contracts/` C# project:
   - `Events/{Service}Events.cs` — sealed records implementing `IIntegrationEvent`.
   - `Events/{Service}EventTypes.cs` — `public static class` with `public const string` discriminators matching `[OutboxEventTypeAttribute]` values in the domain layer.
5. Add the new `.csproj` to `Baseball.Contracts.sln`.
6. Update the `Makefile` — add the new `.csproj` to the `PROJECTS` list.
7. Show the user the proto and event contract files and ask for confirmation.
8. After confirmation, run `make pack VERSION=<next-version>` then `make publish VERSION=<next-version>` from the `Baseball.Contracts/` directory. The `GITHUB_TOKEN` environment variable is pre-loaded in Rider — no need to prompt for it.
9. In the new service's `.csproj`, add a `PackageReference` to the published package at the version just published.

**STOP — show the package reference added to the service. Ask the user to confirm before beginning Phase 3.**

For proto layout conventions, see `references/phase-guide.md`.

---

## Phase 3 — Infrastructure Persistence

**Goal:** EF Core persistence layer with persistence models, mappers, rehydrators, repository, unit of work, outbox writer, and passing unit tests.

**Steps:**

1. Spawn parallel Explore agents to read:
   - `PlayerService/Infrastructure/Persistence/` (all persistence models, configurations, mappers, rehydrators).
   - `PlayerService/Infrastructure/Repositories/` (PlayerRepository, UnitOfWork, SynchronizedRepository).
   - `PlayerService/Infrastructure/Outbox/` — **read `OutboxWriter` only**. Do NOT implement `OutboxPoller`, `OutboxRouteRegistry`, `OutboxMessageDispatcher`, or `OutboxRoute` in this phase — those are Phase 5 (background workers / message broker wiring).
2. Create the equivalent files for the new service. Key patterns:
   - `*PersistenceModel` classes are flat EF DTOs — no domain logic.
   - Hand-written `*Mapper` (domain → persistence) and `*Rehydrator` (persistence → domain via Builder) classes.
   - Repository implements `IPersistenceSynchronizer` and pulls domain events from the aggregate, writing them to the outbox **via `OutboxWriter`** in the same `DbContext` transaction.
   - `ApplicationDbContext` implements both `IApplicationDbContext` and `IOutboxDbContext`.
   - EF configurations live in `Persistence/Configurations/` — one file per entity.
3. Write unit tests for mappers and rehydrators (round-trip: build domain entity → map to persistence → rehydrate back → assert equality).
4. Create `Infrastructure/DependencyInjection.cs` and wire up all infrastructure services. **Do not register outbox routes or the polling publisher here — that belongs in Phase 5.**

**STOP — present created files and test results. Ask the user to confirm before beginning Phase 4.**

---

## Phase 4 — Application and Presentation Layers

**Goal:** All command/query handlers, FluentValidation validators, gRPC service implementations, and handler unit tests wired to DI.

**Steps:**

1. Spawn parallel Explore agents to read:
   - `PlayerService/Application/` (commands, queries, abstractions, DI).
   - `PlayerService/Presentation/` (gRPC services, interceptors, Program.cs).
   - The published contracts for this service in `/Users/brodyschwartz/RiderProjects/Baseball.Contracts/{Service}Service.Contracts/` — read the proto file at `protos/{service}/v1/{service}_service.proto` and the C# event records in `Events/` so you know the exact request/response message types before writing any gRPC translation code.
2. For each command and query in the service's CLAUDE.md:
   - Create `Application/{Aggregate}/{UseCase}/{UseCase}Command.cs` (or Query).
   - Create `Application/{Aggregate}/{UseCase}/{UseCase}CommandHandler.cs` — returns `ErrorOr<T>`, never throws for expected failures.
   - Create `Application/{Aggregate}/{UseCase}/{UseCase}Validator.cs` — FluentValidation rules.
3. Create `Application/DependencyInjection.cs` with assembly scan registration.
4. Implement gRPC service in `Presentation/GRPC/{Aggregate}/{Service}GrpcService.cs`:
   - The generated C# proto types live in the namespace `Baseball.Contracts.{Service}.Api.V1` (from the NuGet package added in Phase 2). Read the `.proto` file at `/Users/brodyschwartz/RiderProjects/Baseball.Contracts/protos/{service}/v1/{service}_service.proto` to confirm exact message and field names before writing translation code.
   - Translate proto request → command/query.
   - Dispatch via the in-house dispatcher.
   - Translate `ErrorOr<T>` → proto response or `RpcException`.
5. Write handler unit tests: mock repository + unit of work, assert correct `ErrorOr` result for success and failure paths. Cover validation failure cases.
6. Wire up `Presentation/DependencyInjection.cs` and `Program.cs` (call `AddDomain()`, `AddApplication()`, `AddInfrastructure(config)`, `AddPresentation()` in order).

**STOP — show created files and test results. Ask the user to confirm before beginning Phase 5.**

---

## Phase 5 — Background Workers (Outbox Poller)

**Goal:** `OutboxPollingPublisher` wired to Kafka with outbox routes registered, tests written, wired to DI.

**Steps:**

1. Read `PlayerService/Infrastructure/BackgroundServices/OutboxPollingPublisher.cs` and `OutboxPollingOptions.cs`.
2. Read `PlayerService/Application/Mappers/PlayerOutboxEventMapper.cs` to understand the domain-event → integration-event mapping pattern.
3. **Look up the Kafka topic names** for this service in the `Baseball.SharedKernel` repository at `/Users/brodyschwartz/RiderProjects/Baseball.SharedKernel/`. Topic names are defined there — do not guess or invent them. The root CLAUDE.md lists the topic naming convention (`ref.baseball.{service-plural}`) but the SharedKernel is the authoritative source for exact topic strings in use.
4. Create the equivalent `{Service}OutboxEventMapper.cs` in `Application/Mappers/`, mapping each `[OutboxEventTypeAttribute]` discriminator to its corresponding `Baseball.Contracts.{Service}.Events.*` record.
5. Register outbox routes in `Infrastructure/DependencyInjection.cs` via `OutboxRouteRegistry` — one route per domain event type, pointing to the correct Kafka topic looked up in step 3.
6. Wire `OutboxPollingPublisher` as a `BackgroundService` in DI.
7. Write tests for the event mapper (assert correct integration event type and field mappings per discriminator).

**STOP — show created files and test results. Ask the user to confirm before beginning Phase 6.**

---

## Phase 6 — EF Migrations and Docker

**Goal:** Initial EF Core migration generated and applied, service added to `docker-compose.yml`.

**Steps:**

1. Run `dotnet ef migrations add InitialSchema --project {Service}/{Service}.csproj --output-dir Infrastructure/Persistence/Migrations` from the solution root.
2. Verify the generated migration file — check that all tables, indexes (including partial indexes for temporal pattern and external ID lookups), and the outbox table are present.
3. Read `PlayerService/Dockerfile` as a reference. Create `{Service}/Dockerfile` following the same pattern.
4. Read `docker-compose.yml` at the repo root. Add a new service block for the new service.
5. Run `docker compose build {service-name}` to verify the image builds cleanly.

**Phase 6 complete — the service is fully constructed. Present a summary of all created files, tests, and the migration.**

---

## Additional Resources

- **`references/phase-guide.md`** — Detailed implementation notes per phase: proto conventions, EF configuration tips, temporal period invariants, outbox route registration syntax.
- **PlayerService** at `PlayerService/` — The canonical reference implementation. When in doubt, read the equivalent PlayerService file.
- **Root CLAUDE.md** — Architecture patterns, stack, DI conventions, identity resolution rules.
- **`Baseball.Contracts/CLAUDE.md`** — Publishing workflow, package naming, versioning conventions.
