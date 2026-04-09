# Construct Service — Detailed Phase Guide

Reference material for the `/construct-service` skill. Load specific sections as needed during each phase.

---

## Phase 1 — Domain Layer Details

### Aggregate Builder Pattern

Every aggregate uses a nested `Builder` class with a private constructor. The aggregate can only be constructed through the builder. Two static entry points exist:

- `Builder.New().AsNewEntity()` — for new entities (generates a new ID, raises creation domain event).
- `Builder.New().SetId(existingId)` — for rehydration from persistence (no domain event raised).

Read `PlayerService/Domain/Player/Player.cs` for the canonical example before implementing any aggregate.

### Strongly-Typed ID Value Objects

Every aggregate has a companion ID value object. Patterns:
- Simple ID: `public sealed class TeamId : ValueObject` with `.New()` → `TeamId.From(Guid.NewGuid())` and `.From(Guid value)`.
- Composite ID: `public sealed class SeasonId : ValueObject` with `(LeagueId, Year)` components — no GUID.

Read `PlayerService/Domain/ValueObjects/PlayerId.cs` as the reference for simple IDs.

### Temporal Identity Period Pattern

If the service's CLAUDE.md specifies temporal periods (e.g. `TeamIdentityPeriod`, `PlayerStatusPeriod`):

Invariants enforced by the aggregate (not the caller):
1. At least one period must exist after creation.
2. Exactly one open period (`EffectiveTo == null`) at all times.
3. Adjacent periods share an exact boundary (no gaps).
4. Periods are non-overlapping and ordered by `EffectiveFrom`.
5. `AddPeriod.effectiveFrom >= currentPeriod.EffectiveFrom` always.

Read `PlayerService/Domain/Player/PlayerStatusPeriod.cs` for the pattern.

### Domain Events

Each domain event is a POCO implementing `IDomainEvent`:

```csharp
[OutboxEventType("player.registered")]
public sealed record PlayerRegistered(PlayerId PlayerId, ...) : IDomainEvent;
```

The string in `[OutboxEventType]` **must exactly match** the discriminator constant in `Baseball.Contracts.{Service}.Events.{Service}EventTypes`. These strings are the cross-service contract — never change them unilaterally.

### Domain Tests Checklist

For each aggregate:
- [ ] Builder happy-path test (all required fields → valid aggregate).
- [ ] Builder invariant tests (each validation rule that throws `DomainException`).
- [ ] Each mutating method: valid input produces expected state change and raises expected domain event.
- [ ] Each mutating method: invalid input throws `DomainException`.
- [ ] Temporal period tests (if applicable): add period, gap prevention, open-period uniqueness.
- [ ] ValueObject equality: two instances with same components are equal.

---

## Phase 2 — Contracts and Proto Details

### Proto File Structure

Follow the `player/v1/player_service.proto` structure exactly. Key conventions:

```proto
syntax = "proto3";
package baseball.{service}.v1;
option csharp_namespace = "Baseball.Contracts.{Service}.Api.V1";

service {Service}Service {
  // Queries — safe, idempotent
  rpc Get{Aggregate}ById(Get{Aggregate}ByIdRequest) returns (Get{Aggregate}ByIdResponse);
  rpc Get{Aggregate}ByExternalId(Get{Aggregate}ByExternalIdRequest) returns (Get{Aggregate}ByExternalIdResponse);

  // Commands — state-changing
  rpc Register{Aggregate}(Register{Aggregate}Request) returns (Register{Aggregate}Response);
}
```

- Use `google.protobuf.StringValue` for nullable strings, `google.protobuf.Timestamp` for dates/times.
- Proto field names are `snake_case`; C# property names are auto-generated as `PascalCase`.
- Each RPC maps 1:1 to one command or query handler in the Application layer.

### C# Contracts Project Structure

```
{Service}Service.Contracts/
├── Events/
│   ├── {Service}Events.cs       # sealed records : IIntegrationEvent
│   └── {Service}EventTypes.cs   # static class with const strings
└── {Service}Service.Contracts.csproj
```

The `.csproj` should reference `Grpc.Tools` for proto code generation and `Google.Protobuf`. Read `PlayerService.Contracts/PlayerService.Contracts.csproj` as the reference.

### Makefile Update

Add the new project to the `PROJECTS` variable in `Baseball.Contracts/Makefile`:

```makefile
PROJECTS := \
    PlayerService.Contracts/PlayerService.Contracts.csproj \
    {Service}Service.Contracts/{Service}Service.Contracts.csproj
```

### Versioning

Bump the minor version when adding a new service (new RPCs, new events). Format: `0.MINOR.0` while pre-1.0. Run:

```bash
make pack VERSION=0.2.0
make publish VERSION=0.2.0
```

---

## Phase 3 — Infrastructure Persistence Details

### Persistence Model Pattern

Each aggregate maps to a flat `*PersistenceModel` (EF DTO). Child entities get their own persistence model. No domain logic belongs here.

```csharp
public class PlayerPersistenceModel
{
    public Guid Id { get; set; }
    public string FullName { get; set; } = null!;
    // navigation properties for child collections
    public List<PlayerAliasPersistenceModel> Aliases { get; set; } = [];
}
```

Read `PlayerService/Infrastructure/Persistence/PersistenceModels/` for all examples.

### Mapper and Rehydrator Pattern

- **Mapper** (`*Mapper.cs`): converts domain aggregate → persistence model on save. Read-only. Pure function.
- **Rehydrator** (`*Rehydrator.cs`): reconstructs domain aggregate from persistence model using the aggregate's `Builder.New().SetId(existingId)...Build()` path. Implements `IRehydrator<TPersistenceModel, TAggregate>`.

Read `PlayerService/Infrastructure/Persistence/Mappers/` and `PlayerService/Infrastructure/Persistence/Rehydrators/` (if present, otherwise check for equivalent pattern in the repository implementation).

### EF Core Configurations

One configuration file per entity in `Persistence/Configurations/`:

```csharp
public class PlayerConfiguration : IEntityTypeConfiguration<PlayerPersistenceModel>
{
    public void Configure(EntityTypeBuilder<PlayerPersistenceModel> builder)
    {
        builder.ToTable("players");
        builder.HasKey(x => x.Id);
        // indexes
        builder.HasIndex(x => x.MlbId).IsUnique(); // external ID
    }
}
```

Indexes to declare:
- Unique index on each external ID column.
- Partial index on `effective_to IS NULL` for temporal period "current" lookups.
- Composite indexes on any composite natural key.
- For high-volume child tables (e.g. `scheduled_games`): indexes on FK columns used in common query filters.

### Repository and Unit of Work

The repository:
1. Implements `IPersistenceSynchronizer` and registers with the unit of work.
2. On `Add` / `Update`: calls the mapper, tracks the aggregate in an internal dictionary.
3. On `FlushAsync` (called by UoW before `SaveChangesAsync`): syncs tracked aggregate state into `DbContext`.
4. After save: calls `aggregate.PullDomainEvents()`, passes each to `OutboxWriter`.

Read `PlayerService/Infrastructure/Repositories/PlayerRepository.cs` and `UnitOfWork.cs` in full before implementing.

### Testable Infrastructure Classes

- **Mapper**: pure function, test with domain entity instances — no EF or DB needed.
- **Rehydrator**: test round-trip: build known aggregate → map → rehydrate → assert field equality.
- **OutboxWriter**: test that domain events produce the correct `OutboxMessage` rows (use in-memory `DbContext`).

---

## Phase 4 — Application + Presentation Details

### Command Handler Pattern

```csharp
public sealed class RegisterPlayerCommandHandler : ICommandHandler<RegisterPlayerCommand, ErrorOr<Guid>>
{
    public async Task<ErrorOr<Guid>> Handle(RegisterPlayerCommand command, CancellationToken ct)
    {
        // 1. Validate business rules (duplicate check, etc.)
        // 2. Build aggregate via Builder
        // 3. repo.Add(aggregate)
        // 4. await _unitOfWork.SaveChangesAsync(ct)
        // 5. return aggregate.Id.Value
    }
}
```

Return `Error.Conflict(...)` for duplicates, `Error.NotFound(...)` for missing entities, `Error.Validation(...)` for business rule failures. Never throw.

### FluentValidation Convention

Validator class name: `{UseCase}CommandValidator` or `{UseCase}QueryValidator`. Registered by assembly scan in `Application/DependencyInjection.cs`. The dispatcher pipeline runs the validator before calling the handler.

Read `PlayerService/Application/Commands/Player/RegisterPlayer/RegisterPlayerValidator.cs` as the reference.

### Proto and Contract Location

Before writing any gRPC translation code, read the source of truth for message types:

- **Proto file:** `/Users/brodyschwartz/RiderProjects/Baseball.Contracts/protos/{service}/v1/{service}_service.proto` — defines every request/response message and field name exactly as generated.
- **C# namespace:** `Baseball.Contracts.{Service}.Api.V1` — the generated types land here after the NuGet package is referenced (added in Phase 2).
- **Event records:** `/Users/brodyschwartz/RiderProjects/Baseball.Contracts/{Service}Service.Contracts/Events/` — sealed records and discriminator constants needed for the outbox mapper (Phase 5).

Do not guess field names from the CLAUDE.md command tables — the proto file is the canonical source for the wire shape.

### gRPC Service Pattern

```csharp
public override async Task<RegisterPlayerResponse> RegisterPlayer(
    RegisterPlayerRequest request, ServerCallContext context)
{
    var command = new RegisterPlayerCommand(...);
    var result = await _dispatcher.SendAsync(command, context.CancellationToken);
    return result.Match(
        id => new RegisterPlayerResponse { PlayerId = id.ToString() },
        errors => throw errors.ToRpcException());
}
```

The `ExceptionMappingInterceptor` converts unhandled exceptions. The gRPC service itself should only handle `ErrorOr` via `.Match(...)`.

### Handler Unit Test Pattern

Mock `IRepository` and `IUnitOfWork` with a mocking framework. Test:
- Happy path: valid command → aggregate created/mutated → correct `ErrorOr` success value.
- Not-found path: repo returns null → `Error.NotFound` result.
- Conflict path: duplicate detected → `Error.Conflict` result.

---

## Phase 5 — Background Worker Details

### Outbox Event Mapper

The mapper translates a domain event discriminator string to an `IIntegrationEvent` record:

```csharp
public class PlayerOutboxEventMapper : IOutboxEventMapper
{
    public IIntegrationEvent? Map(string eventType, string payload)
    {
        return eventType switch
        {
            PlayerEventTypes.PlayerRegistered =>
                JsonSerializer.Deserialize<PlayerRegistered>(payload),
            // ...
            _ => null
        };
    }
}
```

The discriminator strings here **must match** `[OutboxEventType("...")]` on the domain events and the constants in `Baseball.Contracts.{Service}.Events.{Service}EventTypes`.

### Outbox Route Registration

Each domain event type routes to a specific Kafka topic with a partition key strategy:

```csharp
outboxRouteRegistry.Register(new OutboxRoute(
    EventType: PlayerEventTypes.PlayerRegistered,
    Topic: "ref.baseball.players",
    KeySelector: msg => msg.PlayerId.ToString()
));
```

Read `PlayerService/Infrastructure/DependencyInjection.cs` for where route registration happens.

### Testable Mapper Tests

For each discriminator → integration event mapping:
1. Serialize a known payload to JSON.
2. Call `mapper.Map(discriminator, json)`.
3. Assert the result is the correct record type with correct field values.

---

## Phase 6 — EF Migrations and Docker Details

### EF Migration Command

Run from the solution root (requires the `Infrastructure` project to be the target and `Presentation` to be the startup project):

```bash
dotnet ef migrations add InitialSchema \
  --project {Service}/{Service}.csproj \
  --startup-project {Service}/{Service}.csproj \
  --output-dir Infrastructure/Persistence/Migrations
```

Verify the migration contains:
- All aggregate tables with correct column types.
- The `outbox_messages` table.
- All indexes declared in EF configurations (unique, partial, composite).

### Dockerfile Pattern

Read `PlayerService/Dockerfile` in full. The pattern is a multi-stage build:
1. `sdk` stage: `dotnet restore` + `dotnet publish`.
2. `runtime` stage: copy published output from sdk stage, set `ENTRYPOINT`.

The new Dockerfile should use the same base image tags as PlayerService.

### docker-compose.yml Addition

Read the existing `docker-compose.yml` at the repo root. Add a new service block following the same pattern as the existing service, updating:
- Service name (e.g. `team-service`).
- Port mapping.
- Environment variables (connection string, Kafka bootstrap servers).
- `depends_on` for Postgres and Kafka.
