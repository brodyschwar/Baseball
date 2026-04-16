---
name: add-query-endpoint
description: Use this skill when the user asks to add a new query (read) endpoint to a Baseball reference-data service. Guides an agent through inspecting the service, designing the API shape, updating contracts, implementing the full query stack (handler + validator + gRPC service + DI), writing tests, and verifying via live API testing.
version: 0.1.0
---

# Add Query Endpoint — Workflow

The user invokes this skill with a description of the query to add and which service it belongs to (e.g. `/add-query-endpoint PlayerService — GetPlayersByTeamId returning all players who have ever appeared on a given team`). Follow the phases below in order. **Phase gates marked as hard stops require explicit user confirmation before proceeding.**

---

## Core Principles

1. **Read before writing.** Inspect the target service's existing query handlers before writing new ones. Understand what the service already does so the new query is consistent.
2. **PlayerService is the canonical reference.** When in doubt about any pattern (handler structure, validator placement, DI registration, gRPC dispatch), read the equivalent file in `PlayerService/` first.
3. **The API approval gate is a hard stop.** The query shape (proto RPC, request/response messages, HTTP mapping) must be presented to and approved by the user before any contracts or code are written.
4. **Query handlers live in Presentation by default.** Per the repo convention, query handlers live under `Presentation/GRPC/{Aggregate}/{UseCase}/` alongside the gRPC service that dispatches them. Only lift to `Application/Queries/` if the query needs a non-gRPC consumer.
5. **Tests are not optional.** Every handler and validator gets unit tests before the phase is considered complete.

---

## Phase 0 — Orient

Before proposing anything, build a complete picture of the service's current state.

### 0.1 Read the service spec

1. Read the root `/CLAUDE.md` — architecture patterns, naming conventions, persistence model conventions.
2. Read `{Service}/CLAUDE.md` — domain model, aggregate structure, existing queries, persistence notes.

### 0.2 Inspect the existing query surface

For the target service, read:

- The proto file: `/Users/brodyschwartz/RiderProjects/Baseball.Contracts/protos/{service}/v1/{service}_service.proto`
  - Note every existing RPC in the `*QueryService` block, its request/response message shapes, and any `google.api.http` annotations.
- The `{Service}QueryGrpcService.cs` in `Presentation/GRPC/{Aggregate}/`
  - Note how the existing RPCs are dispatched: validator injection pattern, `Handler<TQuery, TResponse>()` resolution, error mapping.
- All existing query handler files under `Presentation/GRPC/{Aggregate}/`
  - Note the query record shape, which `IPlayerDbQueryContext` properties are accessed (which `DbSet<>` / `Include()` chains), and what the response message looks like.
- The existing validators under `Presentation/GRPC/{Aggregate}/Validators/`
  - Note which request fields are validated and how.
- `Presentation/DependencyInjection.cs` — the `RegisterQueryHandlers()` and `RegisterValidators()` methods so you know what pattern to follow when registering the new handler.

### 0.3 Inspect the DB model (if the query requires a new access pattern)

- Read the EF `IApplicationDbContext` (or `I{Service}DbQueryContext`) interface and the `DbContext` implementation in `Infrastructure/Persistence/`.
- Read the relevant persistence model and EF configuration files to understand which columns and indexes exist. If the new query needs a filter or sort on a column that has no index, flag it in your Phase 1 proposal.

### 0.4 Summarize before proposing

Present a short summary to the user:

- What queries currently exist.
- What the new query will need to access (aggregate root, child collections, relationships).
- Any DB access pattern concerns (missing indexes, N+1 risk, raw SQL needed).

Do **not** propose the API shape yet — wait for user feedback on the summary before advancing.

---

## Phase 1 — API Design (Hard Stop)

Using the user's original request and the orientation summary, propose the full query API shape. Present this to the user before touching any file.

### Proto RPC definition

Propose the RPC to add to the `*QueryService` block in the proto file. Follow existing naming conventions:

- Method name: `VerbNoun` (e.g. `GetPlayersByTeamId`, `ListActiveStadiums`)
- Request message: `VerbNounRequest`
- Response message: `VerbNounResponse`
- Use `optional` on nullable fields. Use `repeated` for list fields.
- If the response returns a collection, wrap items in the response message (e.g. `repeated Player players = 1;`) — do not return a bare repeated type.

Example format to present:

```proto
rpc GetPlayersByTeamId(GetPlayersByTeamIdRequest) returns (GetPlayersByTeamIdResponse);

message GetPlayersByTeamIdRequest {
  string team_id = 1;
  optional string season_year = 2;
}

message GetPlayersByTeamIdResponse {
  repeated Player players = 1;
}
```

### HTTP transcoding annotation

For queries that have a natural REST mapping, propose a `google.api.http` annotation. Follow the patterns already in the proto:

- Single-resource lookup by ID: `GET /api/v1/{resource}/{id_field}`
- Multi-criteria query: `GET /api/v1/{resource}` with query params (proto fields automatically become query params in transcoding)
- No `body` annotation needed for GET requests.

If the query is internal-only (cross-service gRPC calls, no expected REST consumer), omit the annotation and state that explicitly.

### Validation rules

List the FluentValidation rules you intend to apply to each request field:

- Required string IDs: `NotEmpty()` + `Must(id => Guid.TryParse(id, out _))`
- Optional string IDs (when provided, must be valid): `When(r => !string.IsNullOrEmpty(r.FieldName), () => RuleFor(…).Must(…))`
- Enum fields: `IsInEnum()` — but only after checking that proto enum values map cleanly to C# enums.
- Numeric range fields: `InclusiveBetween(min, max)`.

### Index / performance note

If the query access pattern is not covered by an existing index, flag it here. Propose the index to add (EF `HasIndex()` in the entity configuration, plus a new migration). Get user sign-off on the index before writing the migration.

---

**Present the complete proposal as a structured block:**

```
New RPC:         GetPlayersByTeamId
Request:         team_id (required GUID string), season_year (optional int32)
Response:        repeated Player players
HTTP mapping:    GET /api/v1/players?team_id={team_id}&season_year={season_year}
Validation:      team_id — NotEmpty, valid GUID; season_year — when present, InclusiveBetween(1900, 2100)
DB access:       Players LEFT JOIN PlayerTeamSeasons WHERE team_id = ? [AND season_year = ?]
Index needed:    player_team_seasons(team_id) — does not currently exist, propose EF HasIndex addition
```

Ask: **"Does this API shape look correct? Any changes before I update the contracts and write code?"**

**Wait for explicit user confirmation before proceeding to Phase 2.**

---

## Phase 2 — Update Contracts

Once the API shape is approved, follow the **`update-contracts`** skill to:

1. Add the new RPC, request message, and response message to the proto file.
2. Add any new enum values to the proto (and matching C# enums if applicable).
3. Bump the package version (patch for additions, minor for breaking changes per pre-production convention).
4. Build, pack, and publish the updated package.
5. Update the `PackageReference` in the target service's `.csproj` and verify `dotnet build` passes.

Invoke the `update-contracts` skill now. When it completes and the service builds cleanly against the new contracts, return here and proceed to Phase 3.

---

## Phase 3 — Implementation Plan (Hard Stop)

Before writing any code, present the implementation plan as a checklist. This gives the user a chance to catch design issues before code exists.

**Implementation checklist to present:**

```
Files to create:
  [ ] Presentation/GRPC/{Aggregate}/{UseCase}/{UseCase}Query.cs
  [ ] Presentation/GRPC/{Aggregate}/{UseCase}/{UseCase}QueryHandler.cs
  [ ] Presentation/GRPC/{Aggregate}/Validators/{UseCase}RequestValidator.cs
  [ ] {Service}.Tests/Presentation/GRPC/{Aggregate}/{UseCase}/
        {UseCase}QueryHandlerTests.cs
        {UseCase}RequestValidatorTests.cs

Files to modify:
  [ ] Presentation/GRPC/{Aggregate}/{Service}QueryGrpcService.cs
        — add constructor parameter: IValidator<{UseCase}Request> _{useCase}Validator
        — add override: Task<{UseCase}Response> {UseCase}(...)
  [ ] Presentation/DependencyInjection.cs
        — RegisterValidators(): add IValidator<{UseCase}Request>
        — RegisterQueryHandlers(): add IQueryHandler<{UseCase}Query, {UseCase}Response>

[If index is needed:]
  [ ] Infrastructure/Persistence/Configurations/{Aggregate}Configuration.cs
        — add HasIndex(…) call
  [ ] run: dotnet ef migrations add Add{Description}Index --project Infrastructure --startup-project {Service}

[If a new translator is needed:]
  [ ] Presentation/Translators/{NewType}Translator.cs
  [ ] Presentation/DependencyInjection.cs — RegisterTranslators()
```

Describe the handler's logic in plain English:
- What EF query it will run (which DbSet, which `.Include()` chains, filter predicates).
- What the response mapping looks like (which translator / field assignments).
- Any edge cases: empty result set returns an empty `repeated` field (not `NOT_FOUND`); single-item not found returns `Error.NotFound`.

Ask: **"Does this plan look correct? Any adjustments before I write the code?"**

**Wait for explicit user confirmation before writing any code.**

---

## Phase 4 — Implement

Work through the checklist from Phase 3 in this order. Mark each item done as you complete it.

### Step 1 — Query record

Create `{UseCase}Query.cs` in `Presentation/GRPC/{Aggregate}/{UseCase}/`.

```csharp
// Pattern from PlayerService: a simple record implementing IQuery<TResponse>
public record {UseCase}Query(/* typed parameters */) : IQuery<{UseCase}Response>;
```

- Use domain types as parameters (e.g. `Guid teamId`, `int? seasonYear`), not raw proto strings. The gRPC service does the parsing before constructing the query.
- Never pass a raw proto message as a query parameter.

### Step 2 — Query handler

Create `{UseCase}QueryHandler.cs` in the same folder.

```csharp
public class {UseCase}QueryHandler(
    I{Service}DbQueryContext _db,
    ITranslator<{PersistenceModel}, Proto{Type}> _translator)          // omit if no translator needed
    : IQueryHandler<{UseCase}Query, {UseCase}Response>
{
    public async Task<ErrorOr<{UseCase}Response>> HandleAsync(
        {UseCase}Query query, CancellationToken cancellationToken = default)
    {
        // 1. Query the read-only DbContext (AsNoTracking is enforced by I{Service}DbQueryContext)
        // 2. Map results using the translator (or inline mapping for simple projections)
        // 3. Return ErrorOr.From(response) on success, Error.NotFound(…) on not-found
    }
}
```

Rules to follow:
- Use `IPlayerDbQueryContext` (read model interface), never the write `IApplicationDbContext`. Read the existing handler files to confirm the interface name in this service.
- Use `.Include()` only for child collections you actually need in the response.
- For list queries returning zero results: return an empty `repeated` field in the response — do **not** return `Error.NotFound`. `NotFound` is reserved for single-item lookups where "this ID does not exist" is an application error.
- Prefer EF LINQ queries over raw SQL unless the query requires trigram search or other SQL features EF cannot express. If raw SQL is needed, document why in a comment.
- For large result sets: add a `limit` / pagination parameter if the query could return unbounded rows. Check how `GetPlayersByIds` handles batching in PlayerService as a reference.

### Step 3 — Validator

Create `{UseCase}RequestValidator.cs` in `Presentation/GRPC/{Aggregate}/Validators/`.

```csharp
public class {UseCase}RequestValidator : AbstractValidator<{UseCase}Request>
{
    public {UseCase}RequestValidator()
    {
        // Validate each field in the proto request message
    }
}
```

Validator rules:
- Validate the **proto request**, not the domain query. The validator runs before any domain parsing.
- Required GUID string fields: `NotEmpty()` + `Must(id => Guid.TryParse(id, out _)).WithMessage("{field_name} must be a valid GUID.")`.
- Optional fields: wrap in `.When(r => !string.IsNullOrEmpty(r.FieldName), () => RuleFor(…))`.
- Enum fields: `.IsInEnum()` if the proto enum maps directly to a C# enum; otherwise validate the integer is within range.
- Do not validate business logic in the validator (e.g. "player must exist") — that belongs in the handler.

### Step 4 — Add the RPC override to the gRPC service

Open `{Service}QueryGrpcService.cs` and make two changes:

**A. Add the validator to the constructor:**
```csharp
IValidator<{UseCase}Request> _{useCaseCamel}Validator,
```

**B. Add the RPC override method:**
```csharp
public override async Task<{UseCase}Response> {UseCase}(
    {UseCase}Request request, ServerCallContext context)
{
    _{useCaseCamel}Validator.EnsureValid(request);
    var query = new {UseCase}Query(/* parse proto fields to typed parameters */);
    var result = await Handler<{UseCase}Query, {UseCase}Response>()
        .HandleAsync(query, context.CancellationToken);

    if (result.IsError) throw result.Errors.ToRpcException();
    return result.Value;
}
```

- Call `EnsureValid(request)` before any domain parsing. This throws `RpcException(InvalidArgument)` immediately if validation fails.
- Parse proto string fields to domain types (e.g. `Guid.Parse(request.TeamId)`) after validation has confirmed they are valid — no try/catch needed.
- The `Handler<TQuery, TResponse>()` helper resolves `IQueryHandler<TQuery, TResponse>` from DI. Do not inject the handler directly into the constructor.

### Step 5 — DI registration

Open `Presentation/DependencyInjection.cs`.

In `RegisterValidators()`:
```csharp
services.AddSingleton<IValidator<{UseCase}Request>, {UseCase}RequestValidator>();
```

In `RegisterQueryHandlers()`:
```csharp
services.AddScoped<IQueryHandler<{UseCase}Query, {UseCase}Response>, {UseCase}QueryHandler>();
```

Registration rules:
- Validators are **singleton** — they are stateless.
- Query handlers are **scoped** — they take `I{Service}DbQueryContext` which is scoped.
- If you added a new translator, register it in `RegisterTranslators()` as singleton if it is stateless.

### Step 6 — Add migration (only if a new index was proposed in Phase 1)

From the service root:

```bash
dotnet ef migrations add Add{Description}Index \
  --project {Service}/Infrastructure \
  --startup-project {Service}/{Service}.csproj
```

Review the generated migration file before proceeding. Confirm it only adds the index and nothing else. If EF generated unwanted schema changes, investigate and revert them before continuing.

### Step 7 — Build check

```bash
dotnet build {Service}/{Service}.csproj
```

Fix all compilation errors before proceeding to tests.

### Step 8 — Unit tests

Create test files under `{Service}.Tests/Presentation/GRPC/{Aggregate}/{UseCase}/`:

**`{UseCase}QueryHandlerTests.cs`**

Write tests covering:
- **Happy path:** Mock `I{Service}DbQueryContext` to return a known set of persistence models; assert the response contains the correctly mapped fields.
- **Not found:** Mock the DbContext to return `null` (for single-item queries); assert `ErrorOr` contains `Error.NotFound`.
- **Empty list:** For collection queries, mock to return empty list; assert response has empty `repeated` field (not an error).
- **Filtering:** If the query has filter parameters (e.g. `seasonYear`), test that the correct subset is returned when the filter is applied.

Use `PlayerService.Tests/` as the structural reference for test organization, builder patterns, and mock setup patterns.

**`{UseCase}RequestValidatorTests.cs`**

Write tests covering:
- **Valid request:** A fully populated, valid request passes validation.
- **Required field missing:** Each required field tested individually for empty/null/whitespace failure.
- **Invalid GUID:** A field that must be a GUID rejects a non-GUID string with the expected message.
- **Optional field invalid when provided:** If an optional field has format requirements, test that an invalid value when non-empty fails validation.
- **Optional field absent:** A valid request with the optional field omitted passes validation.

Run the tests before marking Phase 4 complete:

```bash
dotnet test {Service}.Tests/{Service}.Tests.csproj
```

All tests must pass. Fix failures before proceeding.

---

## Phase 5 — API Testing

Invoke the **`test-api`** skill, scoped to the new query endpoint:

> `/test-api {Service} — {UseCase} (happy path, not found, validation errors, HTTP transcoding if applicable)`

The test-api skill will spin up Docker, generate a test document, execute the tests, and guide you through any failures. Return here after the test-api skill completes with a passing result.

---

## Phase 6 — Update Documentation

After all tests pass, update the two layers of documentation that describe this service's API surface.

### 6.1 Service API doc (`docs/api/{service}-service.md`)

Read the existing file at `docs/api/{service}-service.md` before making any changes.

Add a new entry under the **Queries** section. Follow the exact structure used by the existing query entries in that file. The entry must include:

**Header and one-line description:**
```markdown
### `{UseCase}`

{One sentence describing what this query returns and its primary use case.}
```

**gRPC and HTTP endpoints:**
```markdown
**gRPC:** `/{proto-package}.{ServiceName}QueryService/{UseCase}`
**HTTP:** `{METHOD} /api/v1/{path}`
```
Omit the HTTP line entirely if no `google.api.http` annotation was added to the proto.

**Request block** — JSON example with every field. Mark optional fields with a comment:
```markdown
**Request:**
```json
{
  "team_id": "string (GUID)",
  "season_year": 2024        // optional
}
```
```

**Response block** — JSON example showing the full response shape. For `repeated` fields, show one representative element:
```markdown
**Response:**
```json
{
  "players": [ /* Player[] */ ]
}
```
```

**Validation notes** (only include if there are non-obvious constraints):
```markdown
**Validation:** `team_id` must be a valid GUID. `season_year`, when provided, must be between 1900 and 2100.
```

**Notes** (only include if there is behavior callers need to know — empty list semantics, performance caveats, etc.):
```markdown
**Notes:** Returns an empty list when no players match — never `NOT_FOUND`.
```

Place the new entry in the Queries section, after all existing query entries. Do not reorder existing entries.

### 6.2 README table (`docs/api/README.md`)

Read `docs/api/README.md`. No structural changes are needed — the services table and common conventions sections are stable. Only update this file if:

- The query introduces a **new shared type** (a new message type referenced across multiple RPCs). Add a brief entry to the "Common conventions" section describing it.
- The query introduces a **new enum** that callers need to know about. Document it in the service API doc only (not in the README).

In most cases no change to `README.md` is required. If no update is needed, state that explicitly rather than silently skipping it.

### 6.3 Service CLAUDE.md (`{Service}/CLAUDE.md`)

Read `{Service}/CLAUDE.md`. Add the new query to the **Queries** table in the Use Cases section:

```markdown
| `{UseCase}` | {one-line description matching the pattern of existing rows} |
```

No other changes to the service CLAUDE.md are needed unless the query required a new index, in which case add a bullet to the **Persistence Notes** section describing the new index and why it was added.

### 6.4 Confirm documentation is complete

After updating the docs, present a brief checklist:

```
Documentation updated:
  ✅ docs/api/{service}-service.md — added {UseCase} query entry
  ✅ {Service}/CLAUDE.md — added row to Queries table
  [✅ Infrastructure/Persistence notes updated — new index documented]
  [— docs/api/README.md — no changes required]
```

---

## Phase 7 — Wrap Up

Once all tests pass:

1. Present a brief summary to the user:

```
## Query Endpoint Added — {UseCase}

Proto RPC:    {Service}QueryService/{UseCase}
HTTP route:   {GET /api/v1/...} (or "gRPC only — no transcoding annotation")

Files created:
  - Presentation/GRPC/{Aggregate}/{UseCase}/{UseCase}Query.cs
  - Presentation/GRPC/{Aggregate}/{UseCase}/{UseCase}QueryHandler.cs
  - Presentation/GRPC/{Aggregate}/Validators/{UseCase}RequestValidator.cs
  - {Service}.Tests/Presentation/GRPC/{Aggregate}/{UseCase}/
      {UseCase}QueryHandlerTests.cs
      {UseCase}RequestValidatorTests.cs

Files modified:
  - Presentation/GRPC/{Aggregate}/{Service}QueryGrpcService.cs
  - Presentation/DependencyInjection.cs
  [- Infrastructure/Persistence/Configurations/{Aggregate}Configuration.cs  (if index added)]
  [- Infrastructure/Migrations/...  (if migration added)]
  - {Service}/CLAUDE.md — Queries table updated
  - docs/api/{service}-service.md — new query entry added
  [- docs/api/README.md — only if new shared type introduced]

Test results:
  Unit tests:  ✅ {N} passing
  API tests:   ✅ {N} passing / ❌ {N} failing (see test doc)
```

2. Ask the user if they want to stop the Docker services or leave them running.

---

## Quick Reference — Key File Paths

| What | Where |
|---|---|
| Proto file | `/Users/brodyschwartz/RiderProjects/Baseball.Contracts/protos/{service}/v1/{service}_service.proto` |
| Query record | `Presentation/GRPC/{Aggregate}/{UseCase}/{UseCase}Query.cs` |
| Query handler | `Presentation/GRPC/{Aggregate}/{UseCase}/{UseCase}QueryHandler.cs` |
| Validator | `Presentation/GRPC/{Aggregate}/Validators/{UseCase}RequestValidator.cs` |
| gRPC service | `Presentation/GRPC/{Aggregate}/{Service}QueryGrpcService.cs` |
| DI registration | `Presentation/DependencyInjection.cs` |
| Query context (read) | `Infrastructure/Persistence/{Service}DbContext.cs` → `I{Service}DbQueryContext` |
| Translators | `Presentation/Translators/` |
| Canonical reference | `PlayerService/Presentation/GRPC/Player/GetPlayerById/` |

---

## Common Pitfalls

- **Using the write DbContext in a query handler.** Always inject `I{Service}DbQueryContext` (the read interface), not `IApplicationDbContext`. The read interface wraps all DbSets in `AsNoTracking()`.
- **Returning `NotFound` for an empty list.** A query returning zero results is a valid success. Only return `Error.NotFound` when a single mandatory entity does not exist.
- **Forgetting DI registration.** The handler and validator both require explicit registration in `Presentation/DependencyInjection.cs`. Missing either produces a runtime `InvalidOperationException`, not a compile error.
- **Parsing proto fields before validation.** Call `EnsureValid(request)` first. Calling `Guid.Parse(request.Id)` before validation means a malformed ID causes an unhandled `FormatException` instead of a clean `INVALID_ARGUMENT` response.
- **Adding a constructor parameter to the gRPC service but not a DI registration.** The gRPC service is registered by the `AddGrpc()` scan — its constructor parameters must all be registered in DI. Check `Presentation/DependencyInjection.cs` carefully.
- **Unbounded queries.** Any query that could return a large number of rows should include a `limit` parameter (and document a sensible default). Unbounded list queries against production data are a latency/memory risk.
