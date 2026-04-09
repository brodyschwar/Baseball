using Microsoft.Extensions.Time.Testing;
using StadiumService.Domain;
using StadiumService.Domain.Enums;
using StadiumService.Domain.Events;
using StadiumService.Domain.ValueObjects;
using StadiumServiceTests.Builders;
using Stadium = StadiumService.Domain.Stadium.Stadium;

namespace StadiumServiceTests.Domain.StadiumAggregate;

[TestFixture]
public class StadiumTests
{
    // ── Register ──────────────────────────────────────────────────────────────

    [Test]
    public void TestRegister_WhenValid_ReturnsStadiumAndRaisesEvent()
    {
        var result = Stadium.Register(
            "Fenway Park",
            Location.WithState("Boston", "MA", "USA"),
            new DateOnly(1912, 4, 20),
            StadiumType.OpenAir,
            StadiumOrientation.NE,
            PlayingSurfaceType.NaturalGrass,
            elevation: 19,
            capacity: 37755,
            dimensions: new FieldDimensions(310, 420, 302));

        Assert.That(result.IsError, Is.False);
        var s = result.Value;
        Assert.That(s.Name, Is.EqualTo("Fenway Park"));
        Assert.That(s.Location.City, Is.EqualTo("Boston"));
        Assert.That(s.Elevation, Is.EqualTo(19));
        Assert.That(s.IsActive, Is.True);
        Assert.That(s.DomainEvents, Has.Some.InstanceOf<StadiumRegistered>());
    }

    [Test]
    public void TestRegister_WhenNameIsEmpty_ReturnsValidationError()
    {
        var result = Stadium.Register(
            "",
            Location.WithoutState("Boston", "USA"),
            new DateOnly(1912, 4, 20),
            StadiumType.OpenAir,
            StadiumOrientation.N,
            PlayingSurfaceType.NaturalGrass,
            elevation: 10);

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("Stadium.NameCannotBeEmpty"));
    }

    [Test]
    public void TestRegister_WhenNameTooLong_ReturnsValidationError()
    {
        var result = Stadium.Register(
            new string('A', 201),
            Location.WithoutState("City", "USA"),
            new DateOnly(2000, 1, 1),
            StadiumType.OpenAir,
            StadiumOrientation.N,
            PlayingSurfaceType.NaturalGrass,
            elevation: 100);

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("Stadium.NameTooLong"));
    }

    [TestCase(-1401)]
    [TestCase(15001)]
    public void TestRegister_WhenElevationOutOfRange_ReturnsValidationError(int elevation)
    {
        var result = Stadium.Register(
            "Test Park",
            Location.WithoutState("City", "USA"),
            new DateOnly(2000, 1, 1),
            StadiumType.OpenAir,
            StadiumOrientation.N,
            PlayingSurfaceType.NaturalGrass,
            elevation);

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("Stadium.ElevationOutOfRange"));
    }

    [TestCase(-1400)]
    [TestCase(0)]
    [TestCase(5280)]
    [TestCase(15000)]
    public void TestRegister_WhenElevationAtBoundary_Succeeds(int elevation)
    {
        var result = Stadium.Register(
            "Test Park",
            Location.WithoutState("City", "USA"),
            new DateOnly(2000, 1, 1),
            StadiumType.OpenAir,
            StadiumOrientation.N,
            PlayingSurfaceType.NaturalGrass,
            elevation);

        Assert.That(result.IsError, Is.False);
    }

    [Test]
    public void TestRegister_WhenCapacityIsZero_ReturnsValidationError()
    {
        var result = Stadium.Register(
            "Test Park",
            Location.WithoutState("City", "USA"),
            new DateOnly(2000, 1, 1),
            StadiumType.OpenAir,
            StadiumOrientation.N,
            PlayingSurfaceType.NaturalGrass,
            elevation: 100,
            capacity: 0);

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("Stadium.CapacityMustBePositive"));
    }

    [Test]
    public void TestRegister_WhenDuplicateExternalIdSources_ThrowsDomainException()
    {
        var ids = new[]
        {
            new StadiumExternalId(StadiumExternalIdSource.MlbStatsApi, "1"),
            new StadiumExternalId(StadiumExternalIdSource.MlbStatsApi, "2"),
        };

        Assert.Throws<DomainException>(() =>
            Stadium.Register(
                "Test Park",
                Location.WithoutState("City", "USA"),
                new DateOnly(2000, 1, 1),
                StadiumType.OpenAir,
                StadiumOrientation.N,
                PlayingSurfaceType.NaturalGrass,
                elevation: 100,
                initialExternalIds: ids));
    }

    [Test]
    public void TestRegister_WithInitialExternalIds_EventIncludesThem()
    {
        var ids = new[]
        {
            new StadiumExternalId(StadiumExternalIdSource.MlbStatsApi, "31"),
            new StadiumExternalId(StadiumExternalIdSource.Retrosheet, "BOS07"),
        };

        var result = Stadium.Register(
            "Fenway Park",
            Location.WithoutState("Boston", "USA"),
            new DateOnly(1912, 4, 20),
            StadiumType.OpenAir,
            StadiumOrientation.NE,
            PlayingSurfaceType.NaturalGrass,
            elevation: 19,
            initialExternalIds: ids);

        Assert.That(result.IsError, Is.False);
        var ev = result.Value.DomainEvents.OfType<StadiumRegistered>().Single();
        Assert.That(ev.InitialExternalIds, Has.Count.EqualTo(2));
    }

    // ── UpdateAttributes ──────────────────────────────────────────────────────

    [Test]
    public void TestUpdateAttributes_WhenNameChanges_RaisesEvent()
    {
        var stadium = StadiumBuilder.Fenway();
        stadium.ClearDomainEvents();

        var result = stadium.UpdateAttributes(
            "Fenway Park (Renamed)",
            playingSurface: null,
            clearCapacity: false,
            newCapacity: null,
            clearDimensions: false,
            newDimensions: null);

        Assert.That(result.IsError, Is.False);
        Assert.That(stadium.Name, Is.EqualTo("Fenway Park (Renamed)"));
        Assert.That(stadium.DomainEvents, Has.Some.InstanceOf<StadiumAttributesUpdated>());
    }

    [Test]
    public void TestUpdateAttributes_WhenSurfaceChanges_EventCarriesOldAndNewValues()
    {
        var stadium = StadiumBuilder.Fenway();
        stadium.ClearDomainEvents();

        var result = stadium.UpdateAttributes(
            name: null,
            PlayingSurfaceType.ArtificialTurf,
            clearCapacity: false,
            newCapacity: null,
            clearDimensions: false,
            newDimensions: null);

        Assert.That(result.IsError, Is.False);
        var ev = stadium.DomainEvents.OfType<StadiumAttributesUpdated>().Single();
        Assert.That(ev.OldPlayingSurface, Is.EqualTo(PlayingSurfaceType.NaturalGrass));
        Assert.That(ev.NewPlayingSurface, Is.EqualTo(PlayingSurfaceType.ArtificialTurf));
    }

    [Test]
    public void TestUpdateAttributes_WhenClearCapacity_SetsCapacityToNullAndRaisesEvent()
    {
        var stadium = StadiumBuilder.Fenway(); // Fenway has capacity 37755
        stadium.ClearDomainEvents();

        var result = stadium.UpdateAttributes(
            name: null,
            playingSurface: null,
            clearCapacity: true,
            newCapacity: null,
            clearDimensions: false,
            newDimensions: null);

        Assert.That(result.IsError, Is.False);
        Assert.That(stadium.Capacity, Is.Null);
        Assert.That(stadium.DomainEvents, Has.Some.InstanceOf<StadiumAttributesUpdated>());
    }

    [Test]
    public void TestUpdateAttributes_WhenClearDimensions_SetsDimensionsToNull()
    {
        var stadium = StadiumBuilder.Fenway(); // Fenway has dimensions
        stadium.ClearDomainEvents();

        var result = stadium.UpdateAttributes(
            name: null,
            playingSurface: null,
            clearCapacity: false,
            newCapacity: null,
            clearDimensions: true,
            newDimensions: null);

        Assert.That(result.IsError, Is.False);
        Assert.That(stadium.Dimensions, Is.Null);
    }

    [Test]
    public void TestUpdateAttributes_WhenNothingActuallyChanges_DoesNotRaiseEvent()
    {
        var stadium = StadiumBuilder.Fenway();
        stadium.ClearDomainEvents();

        // Pass the same name — no change
        var result = stadium.UpdateAttributes(
            "Fenway Park",
            playingSurface: null,
            clearCapacity: false,
            newCapacity: null,
            clearDimensions: false,
            newDimensions: null);

        Assert.That(result.IsError, Is.False);
        Assert.That(stadium.DomainEvents, Is.Empty);
    }

    [Test]
    public void TestUpdateAttributes_WhenNameEmpty_ReturnsValidationError()
    {
        var stadium = StadiumBuilder.Fenway();

        var result = stadium.UpdateAttributes(
            "",
            playingSurface: null,
            clearCapacity: false,
            newCapacity: null,
            clearDimensions: false,
            newDimensions: null);

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("Stadium.NameCannotBeEmpty"));
    }

    [Test]
    public void TestUpdateAttributes_WhenCapacityIsZero_ReturnsValidationError()
    {
        var stadium = StadiumBuilder.Fenway();

        var result = stadium.UpdateAttributes(
            name: null,
            playingSurface: null,
            clearCapacity: false,
            newCapacity: 0,
            clearDimensions: false,
            newDimensions: null);

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("Stadium.CapacityMustBePositive"));
    }

    // ── Close ──────────────────────────────────────────────────────────────────

    [Test]
    public void TestClose_WhenValid_SetsClosedOnAndRaisesEvent()
    {
        var stadium = StadiumBuilder.Fenway();
        stadium.ClearDomainEvents();

        var result = stadium.Close(new DateOnly(2050, 9, 30));

        Assert.That(result.IsError, Is.False);
        Assert.That(stadium.ClosedOn, Is.EqualTo(new DateOnly(2050, 9, 30)));
        Assert.That(stadium.IsActive, Is.False);
        Assert.That(stadium.DomainEvents, Has.Some.InstanceOf<StadiumClosed>());
    }

    [Test]
    public void TestClose_EventIncludesOpenedOn()
    {
        var stadium = StadiumBuilder.Fenway();
        stadium.ClearDomainEvents();
        stadium.Close(new DateOnly(2050, 9, 30));

        var ev = stadium.DomainEvents.OfType<StadiumClosed>().Single();
        Assert.That(ev.OpenedOn, Is.EqualTo(new DateOnly(1912, 4, 20)));
        Assert.That(ev.ClosedOn, Is.EqualTo(new DateOnly(2050, 9, 30)));
    }

    [Test]
    public void TestClose_WhenAlreadyClosed_ReturnsConflictError()
    {
        var stadium = StadiumBuilder.Closed();

        var result = stadium.Close(new DateOnly(2000, 1, 1));

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("Stadium.AlreadyClosed"));
    }

    [Test]
    public void TestClose_WhenClosingDateEqualsOpeningDate_ReturnsValidationError()
    {
        var stadium = StadiumBuilder.Fenway(); // opened 1912-04-20

        var result = stadium.Close(new DateOnly(1912, 4, 20));

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("Stadium.ClosingDateNotAfterOpeningDate"));
    }

    [Test]
    public void TestClose_WhenClosingDateBeforeOpeningDate_ReturnsValidationError()
    {
        var stadium = StadiumBuilder.Fenway(); // opened 1912-04-20

        var result = stadium.Close(new DateOnly(1910, 1, 1));

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("Stadium.ClosingDateNotAfterOpeningDate"));
    }

    // ── WasActiveOn ────────────────────────────────────────────────────────────

    [Test]
    public void TestWasActiveOn_WhenDateIsOnOpeningDay_ReturnsTrue()
    {
        var stadium = StadiumBuilder.Fenway(); // opened 1912-04-20
        Assert.That(stadium.WasActiveOn(new DateOnly(1912, 4, 20)), Is.True);
    }

    [Test]
    public void TestWasActiveOn_WhenDateIsBeforeOpeningDay_ReturnsFalse()
    {
        var stadium = StadiumBuilder.Fenway(); // opened 1912-04-20
        Assert.That(stadium.WasActiveOn(new DateOnly(1912, 4, 19)), Is.False);
    }

    [Test]
    public void TestWasActiveOn_WhenStillActiveAndDateIsInFuture_ReturnsTrue()
    {
        var stadium = StadiumBuilder.Fenway();
        Assert.That(stadium.WasActiveOn(new DateOnly(2050, 1, 1)), Is.True);
    }

    [Test]
    public void TestWasActiveOn_WhenClosedAndDateIsOnClosingDay_ReturnsFalse()
    {
        // Half-open interval: [OpenedOn, ClosedOn) — ClosedOn is first day NOT active
        var stadium = StadiumBuilder.Closed(); // closed 1999-12-31
        Assert.That(stadium.WasActiveOn(new DateOnly(1999, 12, 31)), Is.False);
    }

    [Test]
    public void TestWasActiveOn_WhenClosedAndDateIsOneDayBeforeClosingDay_ReturnsTrue()
    {
        var stadium = StadiumBuilder.Closed(); // closed 1999-12-31
        Assert.That(stadium.WasActiveOn(new DateOnly(1999, 12, 30)), Is.True);
    }

    [Test]
    public void TestWasActiveOn_WhenClosedAndDateIsAfterClosingDay_ReturnsFalse()
    {
        var stadium = StadiumBuilder.Closed(); // closed 1999-12-31
        Assert.That(stadium.WasActiveOn(new DateOnly(2000, 1, 1)), Is.False);
    }

    // ── AssignExternalId ───────────────────────────────────────────────────────

    [Test]
    public void TestAssignExternalId_WhenNewSource_AddsAndRaisesEvent()
    {
        var stadium = StadiumBuilder.Fenway();
        stadium.ClearDomainEvents();

        var extId = new StadiumExternalId(StadiumExternalIdSource.MlbStatsApi, "31");
        var result = stadium.AssignExternalId(extId);

        Assert.That(result.IsError, Is.False);
        Assert.That(stadium.ExternalIds, Contains.Item(extId));
        Assert.That(stadium.DomainEvents, Has.Some.InstanceOf<StadiumExternalIdAssigned>());
    }

    [Test]
    public void TestAssignExternalId_WhenExactDuplicateOnSameStadium_IsIdempotent()
    {
        var stadium = StadiumBuilder.Fenway();
        var extId = new StadiumExternalId(StadiumExternalIdSource.MlbStatsApi, "31");
        stadium.AssignExternalId(extId);
        stadium.ClearDomainEvents();

        var result = stadium.AssignExternalId(extId);

        Assert.That(result.IsError, Is.False);
        Assert.That(stadium.ExternalIds, Has.Exactly(1).Items);
        Assert.That(stadium.DomainEvents, Is.Empty);
    }

    [Test]
    public void TestAssignExternalId_WhenSameSourceDifferentValue_ReturnsConflictError()
    {
        var stadium = StadiumBuilder.Fenway();
        stadium.AssignExternalId(new StadiumExternalId(StadiumExternalIdSource.MlbStatsApi, "31"));

        var result = stadium.AssignExternalId(new StadiumExternalId(StadiumExternalIdSource.MlbStatsApi, "99"));

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("Stadium.ExternalIdSourceAlreadyAssigned"));
    }

    // ── RemoveExternalId ───────────────────────────────────────────────────────

    [Test]
    public void TestRemoveExternalId_WhenSourceExists_RemovesAndRaisesEvent()
    {
        var stadium = StadiumBuilder.Fenway();
        stadium.AssignExternalId(new StadiumExternalId(StadiumExternalIdSource.Retrosheet, "BOS07"));
        stadium.ClearDomainEvents();

        var result = stadium.RemoveExternalId(StadiumExternalIdSource.Retrosheet);

        Assert.That(result.IsError, Is.False);
        Assert.That(stadium.ExternalIds, Is.Empty);
        Assert.That(stadium.DomainEvents, Has.Some.InstanceOf<StadiumExternalIdRemoved>());
    }

    [Test]
    public void TestRemoveExternalId_EventIncludesRemovedValue()
    {
        var stadium = StadiumBuilder.Fenway();
        stadium.AssignExternalId(new StadiumExternalId(StadiumExternalIdSource.Retrosheet, "BOS07"));
        stadium.ClearDomainEvents();

        stadium.RemoveExternalId(StadiumExternalIdSource.Retrosheet);

        var ev = stadium.DomainEvents.OfType<StadiumExternalIdRemoved>().Single();
        Assert.That(ev.RemovedValue, Is.EqualTo("BOS07"));
    }

    [Test]
    public void TestRemoveExternalId_WhenSourceNotAssigned_IsIdempotent()
    {
        var stadium = StadiumBuilder.Fenway();
        stadium.ClearDomainEvents();

        var result = stadium.RemoveExternalId(StadiumExternalIdSource.MlbStatsApi);

        Assert.That(result.IsError, Is.False);
        Assert.That(stadium.DomainEvents, Is.Empty);
    }

    // ── Rehydrate ──────────────────────────────────────────────────────────────

    [Test]
    public void TestRehydrate_DoesNotRaiseDomainEvents()
    {
        var original = StadiumBuilder.Fenway();
        var stadium = Stadium.Rehydrate(
            original.Id,
            original.Name,
            original.Location,
            original.OpenedOn,
            original.ClosedOn,
            original.Type,
            original.Orientation,
            original.PlayingSurface,
            original.Elevation,
            original.Capacity,
            original.Dimensions,
            original.ExternalIds);

        Assert.That(stadium.DomainEvents, Is.Empty);
    }

    [Test]
    public void TestRehydrate_PreservesAllProperties()
    {
        var extId = new StadiumExternalId(StadiumExternalIdSource.MlbStatsApi, "31");
        var original = Stadium.Register(
            "Fenway Park",
            Location.WithState("Boston", "MA", "USA"),
            new DateOnly(1912, 4, 20),
            StadiumType.OpenAir,
            StadiumOrientation.NE,
            PlayingSurfaceType.NaturalGrass,
            elevation: 19,
            capacity: 37755,
            dimensions: new FieldDimensions(310, 420, 302),
            initialExternalIds: new[] { extId }).Value;

        var stadium = Stadium.Rehydrate(
            original.Id,
            original.Name,
            original.Location,
            original.OpenedOn,
            original.ClosedOn,
            original.Type,
            original.Orientation,
            original.PlayingSurface,
            original.Elevation,
            original.Capacity,
            original.Dimensions,
            original.ExternalIds);

        Assert.That(stadium.Id, Is.EqualTo(original.Id));
        Assert.That(stadium.Name, Is.EqualTo("Fenway Park"));
        Assert.That(stadium.Elevation, Is.EqualTo(19));
        Assert.That(stadium.ExternalIds, Has.Count.EqualTo(1));
        Assert.That(stadium.IsActive, Is.True);
    }

    // ── TimeProvider ───────────────────────────────────────────────────────────

    [Test]
    public void TestRegister_OccurredAtUsesProvidedTimeProvider()
    {
        var fakeTime = new FakeTimeProvider(new DateTimeOffset(2026, 4, 8, 12, 0, 0, TimeSpan.Zero));

        var result = Stadium.Register(
            "Test Park",
            Location.WithoutState("City", "USA"),
            new DateOnly(2000, 1, 1),
            StadiumType.OpenAir,
            StadiumOrientation.N,
            PlayingSurfaceType.NaturalGrass,
            elevation: 100,
            timeProvider: fakeTime);

        var ev = result.Value.DomainEvents.OfType<StadiumRegistered>().Single();
        Assert.That(ev.OccurredAt, Is.EqualTo(new DateTimeOffset(2026, 4, 8, 12, 0, 0, TimeSpan.Zero)));
    }
}
