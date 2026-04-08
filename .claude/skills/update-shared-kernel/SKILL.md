---
name: update-shared-kernel
description: Use this skill when the user asks to update the Baseball.SharedKernel repository — adding Kafka topic name constants, changing messaging infrastructure (KafkaConsumerWorker, KafkaEventPublisher, KafkaEnvelope), updating DI extensions, or modifying partition key conventions. Guides an agent through auditing the current state, making the requested changes, getting user approval, versioning correctly, publishing the package, and consuming the new version in all affected Baseball repo services.
version: 0.1.0
---

# Update Shared Kernel — Workflow

Use this skill when the Baseball.SharedKernel repository needs to change. Common triggers:

- **Adding a new Kafka topic constant** (most common — required whenever a new service is scaffolded).
- **Adding or updating partition key conventions** in `PartitionKeys.cs`.
- **Evolving the messaging infrastructure** — `KafkaConsumerWorker`, `KafkaEventPublisher`, `KafkaEnvelope`, retry policy, DLQ routing.
- **Updating `KafkaOptions` or `KafkaConsumerOptions`** — adding configuration fields.
- **Updating DI extension methods** (`AddKafkaProducer`, `AddKafkaConsumer`).

## Core Principles

1. **Read before writing.** Audit the current state of the affected files before proposing any change.
2. **Infrastructure only.** SharedKernel owns Kafka plumbing — no domain events, no business logic, no service-specific concerns. Topic name strings and partition key helpers live here; the event payloads and discriminators live in `Baseball.Contracts`.
3. **The approval gate is a hard stop.** Show the full planned diff summary and wait for explicit user confirmation before modifying any file.
4. **Tests are not optional.** Every infrastructure change must be accompanied by a test in `Messaging.Tests/`. Topic constant additions are the only exception (no runtime behavior to verify).
5. **`GITHUB_TOKEN` is pre-loaded in Rider.** Do not prompt the user for it. Just run the Makefile targets.

---

## Phase 0 — Audit the Current State

Navigate to `/Users/brodyschwartz/RiderProjects/Baseball.SharedKernel/`. Read the following before proposing any change:

1. `Messaging/CLAUDE.md` — design principles, naming conventions, DLQ routing rules, and anything flagged as open questions.
2. The specific file(s) affected by the request:
   - **Topic constants:** `Messaging/Conventions/TopicNames.cs`
   - **Partition keys:** `Messaging/Conventions/PartitionKeys.cs`
   - **Producer:** `Messaging/Producer/KafkaEventPublisher.cs`, `Messaging/Producer/IEventPublisher.cs`
   - **Consumer:** `Messaging/Consumer/KafkaConsumerWorker.cs`, `Messaging/Consumer/KafkaConsumerOptions.cs`, `Messaging/Consumer/IEventHandler.cs`
   - **Envelope:** `Messaging/Envelope/KafkaEnvelope.cs`, `Messaging/Envelope/OutboxDeadLetter.cs`
   - **Configuration:** `Messaging/Configuration/KafkaOptions.cs`
   - **DI extensions:** `Messaging/Extensions/KafkaServiceCollectionExtensions.cs`
3. The `Makefile` — note the current `VERSION` default and `PROJECTS` list.
4. The currently published version — check `artifacts/` for the most recent `.nupkg` filename, or read the `PackageReference` version for `Baseball.Messaging` in the consuming service's `.csproj` in the Baseball repo.
5. The relevant test file(s) in `Messaging.Tests/` to understand existing coverage before writing new tests.

Summarize what currently exists in the affected area as a short structured list. This baseline drives the breaking-change assessment in Phase 2.

---

## Phase 1 — Plan and Execute Changes

Make changes as applicable based on the user's directions. Use existing code as the reference for style and patterns — do not deviate.

### Adding Kafka topic name constants (`Messaging/Conventions/TopicNames.cs`)

- Add new `public const string` entries under the appropriate nested static class (`Ref`, `OutboxDlq`, or a new class if a new category is warranted).
- Topic name format: `ref.baseball.{service-plural}` — use kebab-case for multi-word service names (e.g. `ref.baseball.scheduled-games`).
- If the new topic has a corresponding DLQ, add a constant in `OutboxDlq` following the `{sourceTopic}.outbox-dlq` pattern, or simply rely on the `For(string sourceTopic)` helper — only add a named constant if it will be referenced by name in more than one place.
- Do **not** add topic constants for topics that belong to other systems (game data, prediction, etc.) until those services are being built.

### Adding partition key conventions (`Messaging/Conventions/PartitionKeys.cs`)

- Add static helper methods following the existing `ForAggregate(Guid)` and `ForComposite(params object[])` patterns.
- Composite keys use `:` as a separator: `string.Join(":", parts)`.
- Do not add service-specific helpers here — partition key selection is the outbox publisher's responsibility; the helpers here are generic.

### Evolving `KafkaEnvelope<T>` (`Messaging/Envelope/KafkaEnvelope.cs`)

- `KafkaEnvelope<T>` is a sealed record. Adding new `init`-only properties is **non-breaking** if they are optional (nullable or have a default). Making a previously optional field `required` is **breaking**.
- `SchemaVersion` is an `int` on the envelope. If you add a field that changes the wire format in a backward-incompatible way, note that consumers will need to handle both schema versions (or accept a coordinated deployment).
- Update `Builders/EnvelopeBuilder.cs` in the test project if the builder needs to populate new fields.

### Evolving `KafkaConsumerWorker<T>` (`Messaging/Consumer/KafkaConsumerWorker.cs`)

- Retry delays are returned by the virtual `GetDelays()` method — tests override this to return `[0, 1, 1]` ms for speed. Preserve this pattern.
- DLQ headers (`dlq-source-topic`, `dlq-consumer-group`, `dlq-error`, `dlq-failed-at`) must remain stable — removing or renaming them is **breaking** for any DLQ consumer.
- Manual offset commit after successful handler execution is a core invariant. Do not change commit semantics without explicit user instruction and a breaking-version bump.

### Evolving `KafkaOptions` or `KafkaConsumerOptions`

- Adding new optional (nullable) properties is non-breaking.
- Adding new `required` properties is breaking — all consumers must update their `appsettings.json`.

### Evolving DI extension methods (`KafkaServiceCollectionExtensions.cs`)

- Adding new overloads is non-breaking.
- Changing the signature of `AddKafkaProducer` or `AddKafkaConsumer` is breaking — every service's `DependencyInjection.cs` that calls these must be updated.

### Writing tests (`Messaging.Tests/`)

- Follow the `[TestFixture]` / `[SetUp]` / `[TearDown]` / `[Test]` NUnit pattern from `Messaging.Tests/CLAUDE.md`.
- Use Moq for all external dependencies (`IProducer`, `IConsumer`, `ILogger`, etc.).
- Test method names: `Test{Method}_When{Scenario}_{ExpectedOutcome}`.
- Use `Builders/EnvelopeBuilder.cs` to construct test envelopes — do not create envelopes inline in test bodies.
- New consumer behavior tests should subclass the worker with an overridden `GetDelays()` returning zero/minimal delays.
- Topic constant additions do **not** require tests.

---

## Phase 2 — User Approval Gate (Hard Stop)

**Do not modify any file until this gate is passed.**

Present the planned changes as a structured diff summary:

```
TopicNames.cs changes:
  + Added Ref.Leagues = "ref.baseball.leagues"
  + Added Ref.Stadiums = "ref.baseball.stadiums"
  ~ No removals or renames

Test changes:
  (none — topic constants have no runtime behavior to test)

Version assessment:
  Current version: 0.1.1
  Change classification: NON-BREAKING (additions only)
  Proposed new version: 0.1.2
```

**Breaking change classification:**

| Change | Classification |
|---|---|
| Removing or renaming a `TopicNames` or `PartitionKeys` constant | **Breaking** — callers reference by name |
| Adding new constants | Non-breaking |
| Adding optional fields to `KafkaEnvelope<T>` | Non-breaking |
| Adding `required` fields to `KafkaEnvelope<T>` | **Breaking** |
| Removing/renaming `KafkaEnvelope<T>` fields | **Breaking** — JSON deserialization breaks |
| Changing DLQ header names | **Breaking** |
| Changing `IEventPublisher` or `IEventHandler` signatures | **Breaking** |
| Adding new DI extension overloads | Non-breaking |
| Changing `AddKafkaProducer` / `AddKafkaConsumer` signatures | **Breaking** |
| Adding nullable `KafkaOptions` / `KafkaConsumerOptions` properties | Non-breaking |
| Adding `required` `KafkaOptions` / `KafkaConsumerOptions` properties | **Breaking** |

**Version bumping rule (pre-production 0.x):**
- Non-breaking additions → bump **PATCH** (0.1.1 → 0.1.2).
- Breaking changes → bump **MINOR** (0.1.1 → 0.2.0). Breaking changes are cheap in 0.x — prefer correctness.

Ask the user: **"Does this plan look correct? Should I proceed with these changes and publish version X.Y.Z?"**

Wait for explicit confirmation before continuing.

---

## Phase 3 — Build, Pack, and Publish

After user approval, from `/Users/brodyschwartz/RiderProjects/Baseball.SharedKernel/`:

1. Make all file changes planned in Phase 1.
2. Run `make build` to verify the solution compiles cleanly. Fix any errors before proceeding.
3. Run the test suite to confirm no regressions: `dotnet test Messaging.Tests/Messaging.Tests.csproj`.
4. Run `make pack VERSION=<new-version>` — produces `artifacts/Baseball.Messaging.<new-version>.nupkg`.
5. Verify the `.nupkg` appears in `artifacts/` with the correct version in the filename.
6. Run `make publish VERSION=<new-version>` — pushes to GitHub Packages. `GITHUB_TOKEN` is pre-loaded in Rider.
7. Confirm the publish succeeded (exit 0).

---

## Phase 4 — Consume the New Version

For each service in the Baseball repo that needs the updated shared kernel:

1. Open the service's `.csproj` (e.g. `TeamService/TeamService.csproj`).
2. Find the `PackageReference` for `Baseball.Messaging`.
3. Update the `Version` attribute to the newly published version.
4. Flush the local NuGet cache and restore from the Baseball repo root:

```bash
dotnet nuget locals all --clear
dotnet restore {Service}/{Service}.csproj
```

5. Run `dotnet build {Service}/{Service}.csproj` to confirm the package resolves and compiles cleanly.

If the change is **breaking** (e.g. a renamed DI extension, a changed `KafkaEnvelope` field), also update the call sites inside the consuming service — `DependencyInjection.cs`, `OutboxPollingPublisher`, or any code that constructs or reads envelope fields — before marking this workflow complete.

---

## Additional Resources

- **`Messaging/CLAUDE.md`** — Authoritative source for naming conventions, DLQ routing rules, retry policy design, and open questions.
- **`Messaging.Tests/CLAUDE.md`** — Test structure, naming conventions, Moq usage rules, and the `EnvelopeBuilder` pattern.
- **`Messaging/Conventions/TopicNames.cs`** — The single source of truth for Kafka topic strings used by all services. Always reference constants from here rather than writing topic strings inline in service code.
- **`Baseball.Contracts/`** at `/Users/brodyschwartz/RiderProjects/Baseball.Contracts/` — Owns event payload records and `*EventTypes` discriminators. SharedKernel does not own event shapes — if the user asks to add an event record here, redirect them to the `update-contracts` skill instead.
