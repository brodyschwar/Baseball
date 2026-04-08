# CLAUDE.md — Player Service Tests (`PlayerService.Tests`)

## Purpose

Unit tests for the `PlayerService`. The goal is to verify behaviour layer-by-layer:
domain invariants in isolation, application handler logic against mocked boundaries, and
validator rules independently. Integration tests (real PostgreSQL, gRPC transport, outbox
publishing) live outside this project.

The Player Service owns the `Player` aggregate — canonical player identity, aliases used
for name disambiguation across heterogeneous data feeds, external system identifiers
(MLB ID, etc.), core attributes (DOB, handedness, birth city), and status history. Tests
must give us confidence that identity resolution, alias management, and status
transitions are correct, since downstream prediction services depend on them.

## Key Test Dependencies

| Package | Version | Purpose |
|---|---|---|
| `NUnit` | 4.x | Test framework |
| `Moq` | 4.x | Mocking repository / unit-of-work interfaces |
| `Microsoft.Extensions.TimeProvider.Testing` | 9.x | `FakeTimeProvider` for deterministic clock injection |

---

## Project Structure

The folder structure mirrors `PlayerService/`. Each source file gets a corresponding
`*Tests.cs` file at the same relative path.

```
PlayerService.Tests/
├── Domain/
│   ├── Player/
│   │   ├── PlayerTests.cs
│   │   ├── PlayerAliasTests.cs
│   │   └── PlayerStatusPeriodTests.cs
│   ├── ValueObjects/
│   │   ├── PlayerIdTests.cs
│   │   ├── PlayerAliasIdTests.cs
│   │   ├── PlayerStatusPeriodIdTests.cs
│   │   ├── PlayerExternalIdTests.cs
│   │   ├── FullNameTests.cs
│   │   └── BirthCityTests.cs
│   └── Events/
│       └── (event payload tests, if events carry non-trivial logic)
├── Application/
│   ├── Commands/
│   │   ├── RegisterPlayer/
│   │   │   ├── RegisterPlayerHandlerTests.cs
│   │   │   └── RegisterPlayerValidatorTests.cs
│   │   ├── AddAlias/
│   │   │   ├── AddAliasHandlerTests.cs
│   │   │   └── AddAliasValidatorTests.cs
│   │   ├── AssignExternalId/
│   │   │   └── ...
│   │   └── ChangePlayerStatus/
│   │       └── ...
│   └── Queries/
│       ├── GetPlayerById/
│       │   └── GetPlayerByIdHandlerTests.cs
│       ├── GetPlayerByExternalId/
│       │   └── GetPlayerByExternalIdHandlerTests.cs
│       └── ResolvePlayerByName/
│           └── ResolvePlayerByNameHandlerTests.cs
├── Builders/
│   ├── PlayerBuilder.cs
│   ├── PlayerAliasBuilder.cs
│   └── ValidCommands.cs
└── (delete the NUnit `UnitTest1.cs` scaffold placeholder)
```

When the Application and Infrastructure layers do not yet exist in `PlayerService/`,
only the `Domain/` test folder is required. Add `Application/` test folders as the
corresponding source folders are introduced.

---

## Naming Convention

```
Test{UnitOfWork}_When{Premise}_Does{ExpectedOutcome}
```

| Segment | Guidance |
|---|---|
| `{UnitOfWork}` | The method, property, or behaviour being exercised. Use the class or method name (e.g. `Constructor`, `AddAlias`, `AssignExternalId`, `HandleAsync`). |
| `{Premise}` | The specific input condition or state (e.g. `NameIsEmpty`, `AliasAlreadyExists`, `PlayerNotFound`, `ExternalIdConflicts`). |
| `{ExpectedOutcome}` | The observable result (e.g. `ThrowsDomainException`, `ReturnsError`, `RaisesPlayerAliasAdded`, `DoesNotCallRepository`). |

### Examples

```csharp
TestConstructor_WhenFullNameIsEmpty_ThrowsDomainException
TestAddAlias_WhenAliasAlreadyExists_ReturnsError
TestAddAlias_WhenAliasIsNew_RaisesPlayerAliasAdded
TestAssignExternalId_WhenSourceAlreadyAssigned_ReturnsError
TestHandleAsync_WhenPlayerNotFound_ReturnsNotFoundError
TestValidate_WhenDateOfBirthInFuture_FailsValidation
```

---

## Test Class Structure

Each test class maps to one source class. Use `[TestFixture]` on the class and `[Test]` on
each test method. Use `[SetUp]` for shared construction that would otherwise be repeated
across every test in the fixture.

```csharp
[TestFixture]
public class FullNameTests
{
    [Test]
    public void TestConstructor_WhenFirstAndLastProvided_DoesNotThrow()
    {
        Assert.DoesNotThrow(() => new FullName("Shohei", "Ohtani"));
    }

    [Test]
    public void TestConstructor_WhenLastNameIsEmpty_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() => new FullName("Shohei", ""));
    }
}
```

When the class under test has constructor dependencies, build them in `[SetUp]`:

```csharp
[TestFixture]
public class RegisterPlayerHandlerTests
{
    private Mock<IRepository<Player, PlayerId>> _repositoryMock;
    private Mock<IUnitOfWork> _unitOfWorkMock;
    private RegisterPlayerCommandHandler _handler;

    [SetUp]
    public void SetUp()
    {
        _repositoryMock = new Mock<IRepository<Player, PlayerId>>();
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _handler = new RegisterPlayerCommandHandler(_repositoryMock.Object, _unitOfWorkMock.Object);
    }
}
```

---

## Layer-Specific Guidelines

### Domain Layer (`Domain/`)

Domain tests are **pure unit tests** — no mocks, no DI, no async infrastructure.
Construct domain objects directly and assert on the result or on exceptions thrown.

**What to test:**
- **Value object construction:** valid inputs succeed, invalid inputs throw `DomainException`.
  Cover `FullName`, `BirthCity`, `PlayerExternalId`, and the strongly-typed ID value
  objects (equality, `New()` vs `From(Guid)`).
- **`Player` aggregate factory / `Builder`:** required fields enforced, invalid combinations
  rejected, `PlayerRegistered` event raised on creation.
- **Alias management:** `AddAlias` rejects duplicates, `RemoveAlias` rejects unknown aliases,
  `PromoteAlias` swaps the canonical name and raises `PlayerAliasPromoted`. The corresponding
  `PlayerAliasAdded` / `PlayerAliasRemoved` events appear in the aggregate's domain events.
- **External ID assignment:** assigning a `(source, value)` pair raises
  `PlayerExternalIdAssigned`; assigning a second value for an existing source returns an
  error (or throws, depending on the chosen invariant); removing an unknown external ID
  returns an error.
- **Status transitions / `PlayerStatusPeriod`:** transitioning to a new status closes the
  open period, opens a new one, raises `PlayerStatusChanged`. Invalid transitions
  (e.g. transitioning to the current status) are rejected.
- **Core attribute updates:** `UpdateCoreAttributes` raises `PlayerCoreAttributesUpdated`
  only when at least one attribute actually changed.
- **Domain event collection:** after each mutating operation, the expected event is
  present in `PullDomainEvents()`, and pulling clears the list.

**Example — aggregate invariant:**

```csharp
[Test]
public void TestAddAlias_WhenAliasIsNew_AddsAliasAndRaisesEvent()
{
    var player = PlayerBuilder.Active();
    var result = player.AddAlias(new FullName("Sho", "Ohtani"));

    Assert.That(result.IsError, Is.False);
    Assert.That(player.Aliases, Has.Some.Matches<PlayerAlias>(a => a.Name.Last == "Ohtani"));
    Assert.That(player.PullDomainEvents(), Has.Some.InstanceOf<PlayerAliasAdded>());
}

[Test]
public void TestAddAlias_WhenAliasAlreadyExists_ReturnsErrorAndRaisesNoEvent()
{
    var player = PlayerBuilder.Active();
    player.AddAlias(new FullName("Sho", "Ohtani"));
    player.PullDomainEvents();

    var result = player.AddAlias(new FullName("Sho", "Ohtani"));

    Assert.That(result.IsError, Is.True);
    Assert.That(player.PullDomainEvents(), Is.Empty);
}
```

---

### Application Layer (`Application/`)

Application tests cover command and query handlers, plus `FluentValidation` validators.
Handlers interact with repository interfaces and `IUnitOfWork` — mock only those.

**What to mock:**
- `IRepository<Player, PlayerId>`
- `IUnitOfWork`
- Any cross-cutting infrastructure abstraction the handler depends on (clock, etc.)

**What not to mock:**
- The `Player` aggregate or its child entities — construct real instances using test builders.
- Value objects (`FullName`, `PlayerExternalId`, etc.) — construct them directly.
- The command or query record itself — it is plain data.

**Command handler pattern:**

```csharp
[Test]
public async Task TestHandleAsync_WhenCommandIsValid_PersistsPlayerAndCommits()
{
    var command = ValidCommands.RegisterPlayer();

    var result = await _handler.HandleAsync(command, CancellationToken.None);

    Assert.That(result.IsError, Is.False);
    _repositoryMock.Verify(r => r.AddAsync(It.IsAny<Player>(), It.IsAny<CancellationToken>()), Times.Once);
    _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
}

[Test]
public async Task TestHandleAsync_WhenAliasAlreadyExists_ReturnsErrorAndDoesNotCommit()
{
    var existing = PlayerBuilder.Active();
    _repositoryMock.Setup(r => r.GetByIdAsync(existing.Id, It.IsAny<CancellationToken>()))
                   .ReturnsAsync(existing);
    existing.AddAlias(new FullName("Sho", "Ohtani"));

    var result = await _handler.HandleAsync(
        new AddAliasCommand(existing.Id, "Sho", "Ohtani"),
        CancellationToken.None);

    Assert.That(result.IsError, Is.True);
    _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
}
```

**Query handler pattern:**

Tests should cover the success path, the not-found path, and — for identity-resolution
queries (`GetPlayerByExternalId`, `ResolvePlayerByName`) — both an exact-match path and an
alias-match path. Identity resolution is the primary value of this service, so its query
handlers warrant the most thorough coverage.

**Validator pattern:**

```csharp
[Test]
public void TestValidate_WhenFirstNameIsEmpty_FailsValidation()
{
    var validator = new RegisterPlayerCommandValidator();
    var result = validator.Validate(new RegisterPlayerCommand("", "Ohtani", new DateOnly(1994, 7, 5), null));

    Assert.That(result.IsValid, Is.False);
    Assert.That(result.Errors, Has.Some.Matches<ValidationFailure>(e => e.PropertyName == "FirstName"));
}
```

---

## Moq Usage Rules

Use Moq **only** when the code under test depends on an interface that crosses a layer
boundary.

| Dependency | Mock it? |
|---|---|
| `IRepository<Player, PlayerId>` | Yes — represents a DB boundary |
| `IUnitOfWork` | Yes — represents a DB transaction boundary |
| `TimeProvider` (clocks) | No — use `FakeTimeProvider` from `Microsoft.Extensions.TimeProvider.Testing` |
| Other external system clients | Yes — represents an infrastructure boundary |
| `Player` aggregate / `PlayerAlias` / `PlayerStatusPeriod` | No — construct real instances via builders |
| Value objects (`FullName`, `PlayerExternalId`, IDs) | No — construct real instances |
| Commands / queries | No — they are plain data records |

### `FakeTimeProvider` pattern

All command handlers accept a `TimeProvider` constructor parameter. Inject a pinned
`FakeTimeProvider` in every handler test to keep timestamps deterministic:

```csharp
private static readonly FakeTimeProvider FakeTime =
    new(new DateTimeOffset(2026, 4, 8, 0, 0, 0, TimeSpan.Zero));

// constructor
_handler = new SomeCommandHandler(_repositoryMock.Object, _unitOfWorkMock.Object, FakeTime);
```

Use a `static readonly` field (not `[SetUp]`) so the instance is shared across all tests
in the fixture — `FakeTimeProvider` is stateless for read-only usage and there is no need
to reset it between tests.

---

## Test Builders

Keep static builder classes in a `Builders/` folder at the root of the test project.

```
PlayerService.Tests/
└── Builders/
    ├── PlayerBuilder.cs
    ├── PlayerAliasBuilder.cs
    └── ValidCommands.cs
```

Builders should produce *valid by default* aggregates with optional overrides for the
fields each test cares about. Prefer `Active()`, `Retired()`, `WithAlias(...)`,
`WithExternalId(source, value)` style helpers over a single god-builder.

```csharp
public static class PlayerBuilder
{
    // statusEffectiveFrom is pinned to a fixed past date so that tests using
    // statusHistory.First().EffectiveFrom.AddDays(1) as a ChangeStatus argument
    // remain safely in the past regardless of when the tests run.
    public static Player Active(string first = "Shohei", string last = "Ohtani") =>
        Player.Register(
            new FullName(first, last),
            new DateOnly(1994, 7, 5),
            new BirthCity("Oshu", "Japan", "Iwate"),
            BattingHandedness.Left,
            ThrowingHandedness.Right,
            heightInches: 76,
            debutDate: new DateOnly(2018, 3, 29),
            statusEffectiveFrom: new DateOnly(2018, 3, 29)).Value;
}
```

**Why the fixed `statusEffectiveFrom`:** `ChangeStatus` enforces that `effectiveFrom` is not in the future. If `statusEffectiveFrom` defaulted to `DateOnly.FromDateTime(DateTime.UtcNow)`, then calling `player.StatusHistory.First().EffectiveFrom.AddDays(1)` in a test would produce a tomorrow date and trigger the domain guard. Pinning to `2018-03-29` keeps all relative-date patterns in tests safely in the past.

---

## Assertions

Prefer NUnit's constraint model (`Assert.That`).

```csharp
Assert.That(result.IsError, Is.False);
Assert.That(result.Value.FullName.Last, Is.EqualTo("Ohtani"));
Assert.That(player.Aliases, Has.Exactly(1).Matches<PlayerAlias>(a => a.Name.First == "Sho"));
Assert.That(player.PullDomainEvents(), Has.Exactly(1).InstanceOf<PlayerRegistered>());
```

For `ErrorOr<T>` results, assert on `IsError` first, then on either `FirstError.Type` /
`FirstError.Code` (failure path) or `Value` (success path). Do not access `Value` on an
errored result — it will throw and obscure the real failure.

---

## What This Project Does Not Cover

| Concern | Where it lives |
|---|---|
| EF Core persistence (real PostgreSQL, mappers, rehydrators against a DB) | Integration test project |
| Outbox serialization and Kafka publishing | Integration test project |
| gRPC transport / proto mapping / interceptor pipeline | Integration test project |
| End-to-end identity resolution against a seeded database | Integration test project |
