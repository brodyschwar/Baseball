---
name: update-contracts
description: Use this skill when the user asks to update the API surface of a service — adding or changing proto RPCs/messages, adding new integration event records, or updating event type discriminators. Guides an agent through auditing the current contracts, making the requested changes, getting user approval, versioning correctly, publishing the package, and consuming the new version in the Baseball repo.
version: 0.1.0
---

# Update Contracts — Workflow

Use this skill any time the API surface of a service needs to change: new proto RPCs, new messages, new integration events, new enums, or corrections to existing contracts in `Baseball.Contracts`.

## Core Principles

1. **Read before writing.** Always audit the current state of the affected contracts before touching anything. You need the baseline to assess breaking vs. non-breaking.
2. **Proto and C# stay in sync.** Every proto enum must have a matching C# enum in `*Enums.cs`. Every proto RPC must be reflected in the gRPC service implementation (Phase 2 handles contracts only — service implementation changes belong to the service repo).
3. **The approval gate is a hard stop.** Show the full set of planned changes and wait for explicit user confirmation before modifying any file.
4. **Versioning is a deliberate decision.** Determine breaking vs. non-breaking before proposing a version bump. Explain your reasoning.
5. **`GITHUB_TOKEN` is pre-loaded in Rider.** Do not prompt the user for it. Just run the Makefile targets.

---

## Phase 0 — Audit the Current Surface

Before proposing any change:

1. Navigate to `/Users/brodyschwartz/RiderProjects/Baseball.Contracts/`.
2. Read `CLAUDE.md` in that repo to confirm publishing conventions and any open design questions.
3. Read the affected service's proto file at `protos/{service}/v1/{service}_service.proto`.
4. Read the affected service's C# contracts:
   - `{Service}Service.Contracts/{Service}Events.cs`
   - `{Service}Service.Contracts/{Service}EventTypes.cs`
   - `{Service}Service.Contracts/{Service}Enums.cs` (if it exists)
   - `{Service}Service.Contracts/{Service}Service.Contracts.csproj`
5. Read the `Makefile` — note the current `PROJECTS` list and the `VERSION` default.
6. Determine the **currently published version** of the affected package by checking the `artifacts/` directory for the most recent `.nupkg` filename, or by reading the `PackageReference` version in the consuming service's `.csproj` in the Baseball repo.

Summarize the current surface (RPCs, messages, events, discriminators, enums) in a short structured list before proposing changes. This baseline is your breaking-change reference.

---

## Phase 1 — Plan and Execute Changes

Using the directions the user provided, make the following changes as applicable. Read the equivalent `PlayerService.Contracts` files as the reference pattern for anything unfamiliar.

### Proto changes (`protos/{service}/v1/{service}_service.proto`)

- **Add RPC:** append to the appropriate service block (`*QueryService` or `*CommandService`). Follow existing naming: `VerbNoun` for the method, `VerbNounRequest` / `VerbNounResponse` for messages.
- **Add message:** define new `message` blocks below the existing ones. Use `optional` for nullable fields; proto3 scalars are implicitly optional from the wire perspective but use `optional` to distinguish "not set" from zero/empty.
- **Add enum:** define `enum` blocks. Always include an `UNSPECIFIED = 0` value.
- **Never remove or renumber existing fields or enum values** — that is a breaking change requiring a version bump (assessed in Phase 2).

### C# event records (`{Service}Events.cs`)

- Add new `sealed record` types implementing `IIntegrationEvent`.
- Follow the existing record structure: named properties, `DateTimeOffset OccurredAt` last.
- Payload helper records (e.g. `FullNamePayload`) live in the same file.

### Event type discriminators (`{Service}EventTypes.cs`)

- Add `public const string` entries matching the `[OutboxEventTypeAttribute]` discriminators defined in the domain layer. Format: `"{aggregate}.{kebab-event-name}"` (e.g. `"player.status-changed"`).
- Add Kafka topic constants in the companion `{Service}Topics` static class if a new topic is introduced. Format: `"ref.baseball.{service-plural}"` — but always verify the exact topic name in `Baseball.SharedKernel` at `/Users/brodyschwartz/RiderProjects/Baseball.SharedKernel/` before writing it.

### C# enums (`{Service}Enums.cs`)

- Mirror every proto enum with a C# enum of the same name. `UNSPECIFIED = 0` maps to `Unspecified = 0`. Values use PascalCase.

### New service contracts project (only when adding a brand-new service)

1. Create `{Service}Service.Contracts/{Service}Service.Contracts.csproj` following `PlayerService.Contracts.csproj` as the template.
2. Create `Events/{Service}Events.cs`, `Events/{Service}EventTypes.cs`, `Events/{Service}Enums.cs`, and `Events/IIntegrationEvent.cs` (copy from PlayerService.Contracts — do not create a separate shared package).
3. Add the new `.csproj` to `Baseball.Contracts.sln` (use `dotnet sln add`).
4. Add the new `.csproj` path to the `PROJECTS` variable in the `Makefile`.

---

## Phase 2 — User Approval Gate (Hard Stop)

**Do not modify any file until this gate is passed.**

Present the planned changes as a structured diff summary:

```
Proto changes:
  + Added RPC: GetLeagueStructureOn (to LeagueQueryService)
  + Added message: GetLeagueStructureOnRequest / GetLeagueStructureOnResponse
  ~ No removals or renumberings

C# event changes:
  + Added record: LeagueExternalIdAssigned
  + Added const: LeagueEventTypes.LeagueExternalIdAssigned = "league.external-id-assigned"
  ~ No removals

Version assessment:
  Current version: 0.1.0
  Change classification: NON-BREAKING (additions only)
  Proposed new version: 0.1.1
```

**Breaking change classification:**
- **Breaking (bump MINOR in 0.x):** removing an RPC, removing a message field, renaming an existing field, changing a field number, removing an enum value, changing an event discriminator string, removing a `const` from `*EventTypes`.
- **Non-breaking (bump PATCH):** adding new RPCs, adding new messages, adding new fields to existing messages, adding new enum values, adding new event types.

> During pre-production (0.x versions), breaking changes are cheap per the CLAUDE.md posture. Prefer correctness over continuity, but still document what broke.

Ask the user: **"Does this plan look correct? Should I proceed with these changes and publish version X.Y.Z?"**

Wait for explicit confirmation before continuing.

---

## Phase 3 — Build, Pack, and Publish

After user approval, from `/Users/brodyschwartz/RiderProjects/Baseball.Contracts/`:

1. Make all file changes planned in Phase 1.
2. Run `make build` to verify the proto codegen and C# compilation succeed. Fix any errors before proceeding.
3. Run `make pack VERSION=<new-version>` — this produces `.nupkg` files in `artifacts/`.
4. Verify the expected `.nupkg` files appear in `artifacts/` with the correct version in their filename.
5. Run `make publish VERSION=<new-version>` — this pushes to GitHub Packages. The `GITHUB_TOKEN` environment variable is pre-loaded in Rider; do not prompt the user.
6. Confirm the publish succeeded (exit 0 from the make target).

---

## Phase 4 — Consume the New Version

For each service in the Baseball repo that needs the updated contracts:

1. Open the service's `.csproj` (e.g. `TeamService/TeamService.csproj`).
2. Find the `PackageReference` for the affected contracts package (e.g. `Baseball.Contracts.Team`).
3. Update the `Version` attribute to the newly published version.
4. From the Baseball repo root, flush the local NuGet cache for that package and restore:

```bash
dotnet nuget locals all --clear
dotnet restore {Service}/{Service}.csproj
```

5. Run `dotnet build {Service}/{Service}.csproj` to confirm the new package resolves and compiles cleanly against the consuming service.

If the build fails due to a breaking contract change, help the user update the consuming service's code (gRPC service impl, outbox event mapper, etc.) to match the new surface before considering this workflow complete.

---

## Additional Resources

- **`Baseball.Contracts/CLAUDE.md`** — Publishing workflow, SemVer conventions, scope of this repo.
- **`Baseball.SharedKernel`** at `/Users/brodyschwartz/RiderProjects/Baseball.SharedKernel/` — Authoritative source for Kafka topic name constants. Always verify topic strings here rather than inventing them.
- **`PlayerService.Contracts/`** — Canonical reference for project layout, csproj structure, and event record style.
- **`protos/player/v1/player_service.proto`** — Canonical reference for proto file conventions (package name, C# namespace option, service/message naming).
