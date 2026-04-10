---
name: update-docs
description: This skill should be used when the user asks to "update docs", "update documentation", "sync docs to code", "update the CLAUDE.md", "refresh the docs", or says "/update-docs". Audits one or more CLAUDE.md files against the actual code, updates them to reflect what is implemented, and reports any conflicts between what was documented as the intended design versus what actually exists.
version: 0.1.0
---

# Update Docs — Documentation Sync Workflow

Audit and update CLAUDE.md documentation to match the code as it actually exists. Documentation should describe what is implemented, not what is planned or aspirational.

---

## Core Principles

1. **Code is the source of truth.** Update documentation to match the code. Never change code to match documentation.
2. **Distinguish fact from plan.** If documentation describes something that doesn't yet exist in code, that is a *conflict* to report — not something to silently remove or silently preserve.
3. **Preserve intent sections.** Do not erase design rationale, out-of-scope notes, or architectural decision records unless the code has moved in a different direction. These are valuable even when the code hasn't caught up.
4. **Use parallel agents aggressively.** Reading code across four layers at once is faster and avoids context pollution. Each agent should return structured findings.
5. **Standard layout.** All updated CLAUDE.md files must follow the Standard Layout defined below.

---

## Standard CLAUDE.md Layout

Every service-level CLAUDE.md should follow this layout. Omit sections that genuinely don't apply (e.g., no external IDs → omit external ID section). Do not add a file structure section.

```markdown
# CLAUDE.md — {Service Name}

{One-paragraph purpose: what this service owns, what downstream services use it for.}

Out of scope: {comma-separated list of explicitly out-of-scope concerns.}

---

## Architecture

**{Pattern name}** (e.g., Clean Architecture + DDD + CQRS), per the repo-wide conventions in root CLAUDE.md. Dependency rule: {layer dependencies}.

**Tech stack:** {stack items}.

**Auth / tenancy:** {auth posture — no auth, API key, etc.}

**Notable deviations from root conventions:** {list any. If none, omit this sub-section.}

**Reference implementation:** {which other service to use as a reference, if any.}

---

## Domain Model

### Aggregate: `{AggregateName}` (root)

```
{AggregateName} (AggregateRoot<{AggregateId}>)
├── {Field}    ({Type})    — {notes if non-obvious}
└── ...
```

{Prose explaining any non-obvious design decisions for the aggregate.}

### Child entity: `{EntityName}` (repeat per child entity)

```
{EntityName} (Entity<{EntityId}>)
├── ...
```

{Prose for design decisions.}

### Value object: `{ValueObjectName}` (repeat per non-trivial value object)

```
{ValueObjectName} (ValueObject)
├── ...
```

---

## Commands

| Command | Notes |
|---|---|
| `{CommandName}` | {Brief description. Key invariants. Event raised.} |

---

## Queries

| Query | Notes |
|---|---|
| `{QueryName}({params})` | {What it returns and when it's used.} |

---

## Domain Events (topic `{kafka-topic}`)

| Event | Discriminator |
|---|---|
| `{EventName}` | `{discriminator-string}` |

---

## Design Notes

{Key design decisions and trade-offs that are not obvious from reading the code. Architectural decision records. Patterns applied and why. This section should be opinionated and useful to someone who needs to extend the service.}
```

---

## Phase 0 — Determine Scope

Parse the user's request to determine what to document:

- **Single service** (e.g., "update docs for StadiumService") → scope is that service's directory.
- **All services** (e.g., "update all docs") → scope is every service with a CLAUDE.md in the repo root. List them and confirm with the user before proceeding.
- **Ambiguous** → ask the user to clarify before proceeding.

For each service in scope, identify:
1. The service directory path (e.g., `StadiumService/`)
2. The existing `CLAUDE.md` path (e.g., `StadiumService/CLAUDE.md`)
3. Whether contracts exist at `/Users/brodyschwartz/RiderProjects/Baseball.Contracts/`

---

## Phase 1 — Deep Code Dive (parallel agents)

For each service in scope, spawn **four parallel Explore agents** — one per layer. Each agent should return a structured inventory of what it found.

### Agent 1 — Domain Layer

Read everything in `{Service}/Domain/`:
- All aggregate root classes: name, base class (`AggregateRoot<TId>`), constructor signature, all fields/properties, all mutating methods and their invariants, all domain events raised.
- All child entity classes: name, base class (`Entity<TId>`), all fields.
- All value objects: name, fields, equality components.
- All enums: name, members.
- All domain event classes: name, `[OutboxEventTypeAttribute]` discriminator string.
- Strongly-typed IDs: which ones exist, whether `.New()` and `.From(Guid)` are present.
- Temporal period patterns: are any child entities using `EffectiveFrom`/`EffectiveTo`?

**Return:** A complete inventory in structured form. Include exact type names and discriminator strings.

### Agent 2 — Application Layer

Read everything in `{Service}/Application/`:
- All commands: class name, properties, handler return type.
- All queries: class name, properties, handler return type.
- All validators: which commands/queries have FluentValidation validators and what rules are present.
- Abstractions: what repository and context interfaces are defined.
- DI registration: what is registered in `DependencyInjection.cs`.

**Return:** A complete list of commands, queries, and validators with their signatures.

### Agent 3 — Infrastructure and Background Services

Read `{Service}/Infrastructure/`:
- Persistence models: which `*PersistenceModel` classes exist, what columns they map.
- EF configurations: which `IEntityTypeConfiguration<T>` classes exist, what indexes are declared.
- Repository implementations: which repository classes exist, what interfaces they implement.
- Outbox: what outbox infrastructure exists (`OutboxWriter`, `OutboxPollingPublisher`, `OutboxRouteRegistry`, routes registered).
- Background services: any `BackgroundService` subclasses and what they do.
- DI registration: what is registered.

**Return:** Inventory of persistence models, configs, repositories, and outbox wiring.

### Agent 4 — Presentation and Contracts

Read `{Service}/Presentation/` (or the root for gRPC files):
- gRPC service implementations: class names, RPC methods implemented.
- Interceptors registered.

Also read the corresponding contracts in `/Users/brodyschwartz/RiderProjects/Baseball.Contracts/`:
- Proto file: RPCs defined, request/response message types.
- C# event records: integration event classes, event type constants.

**Return:** List of RPCs in the proto vs. RPCs implemented in the gRPC service class. List of integration event types in contracts vs. domain event discriminators in the Domain layer.

---

## Phase 2 — Read Existing Documentation

Read the existing `{Service}/CLAUDE.md` in full. Extract:

1. **Domain model claims:** what aggregates, entities, value objects, enums, and fields the doc describes.
2. **Command list:** every command named in the Commands table.
3. **Query list:** every query named in the Queries table.
4. **Event list:** every event and discriminator in the Domain Events table.
5. **Design decisions:** any architectural decision records or design rationale described.

---

## Phase 3 — Compare and Identify Conflicts

Cross-reference the Phase 1 findings against the Phase 2 documentation. Categorize every discrepancy:

### Category A — Documentation Accurate ✓
Things the doc describes that exist in code exactly as described. No action needed.

### Category B — Documentation Stale (update required)
Things the doc describes that exist in code **but are wrong** — wrong field name, wrong type, wrong discriminator string, renamed class, etc.
- Action: update the doc to match the code.

### Category C — Undocumented Code (add to docs)
Things that exist in code but are **not mentioned** in the documentation at all.
- Action: add them to the documentation following the standard layout.

### Category D — Documented But Not Implemented (conflict — flag to user)
Things the doc says should exist but **do not exist in code**. These are planned features, stale aspirational content, or items that were removed.
- Action: **do not silently remove or silently preserve**. Report each one as a conflict. Ask the user whether to remove or mark as planned.
- Exception: "Out of scope" and "Design Notes" sections are intentional prose — do not flag their content as conflicts unless the code directly contradicts them.

### Category E — Contract Mismatches (flag to user)
RPCs defined in the proto but not implemented in the gRPC service (or vice versa). Integration event types in the contracts package that have no matching domain event discriminator (or vice versa).
- Action: flag each one as a conflict. Do not silently add or remove.

---

## Phase 4 — Update the CLAUDE.md

Produce an updated `{Service}/CLAUDE.md` following the Standard Layout.

Rules:
- Incorporate all Category B and C changes.
- For Category D conflicts, preserve the flagged items **with a `<!-- CONFLICT: documented but not implemented -->` comment** until the user resolves them.
- For Category E conflicts, add a `<!-- CONFLICT: proto RPC 'X' has no gRPC implementation -->` comment on the relevant line.
- Keep all design rationale, out-of-scope notes, and decision records that are still consistent with the code.
- Remove or update design notes only if the code has clearly moved in a different direction.
- Do not add a file structure section.
- Do not add aspirational content — only document what is implemented.

Write the file using the Edit or Write tool.

---

## Phase 5 — Report to User

After writing the file, produce a clear summary report:

```
## Documentation Update — {Service Name}

### Updated
- {Brief description of each change made: e.g., "Added `Dimensions` value object — was missing from Domain Model section"}
- ...

### Conflicts Found

#### Not Implemented (documented but absent in code)
- `{CommandName}` — listed in Commands table but no handler or command class found.
- `{QueryName}` — listed in Queries table but no handler found.
- {etc.}

#### Contract Mismatches
- Proto RPC `{RpcName}` defined in proto but no gRPC service method found.
- Domain event `{EventName}` has discriminator `{x}` but contracts package uses `{y}`.
- {etc.}

### No Action Taken
- {Items that were already accurate and needed no change.}
```

If there are no conflicts, say so explicitly. If there are conflicts, ask the user how to resolve them before closing out.

---

## Multi-Service Mode

When updating multiple services, process them sequentially (not in parallel) so that findings from one service don't interfere with another and so the user can review each report before the next service is processed. After each service, pause and show the report. Ask "Continue to next service?" before proceeding.
