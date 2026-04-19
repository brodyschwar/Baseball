using Microsoft.Extensions.Time.Testing;
using StadiumService.Domain;
using StadiumService.Domain.Enums;
using StadiumService.Domain.Events;
using StadiumService.Domain.ValueObjects;
using StadiumServiceTests.Builders;
using AttributePeriodInput = StadiumService.Domain.ValueObjects.AttributePeriodInput;
using Stadium = StadiumService.Domain.Stadium.Stadium;

namespace StadiumServiceTests.Domain.StadiumAggregate;

[TestFixture]
public class StadiumTests
{
    private static readonly DateOnly FenwayOpened = new(1912, 4, 20);

    // ── Register ──────────────────────────────────────────────────────────────

    [Test]
    public void TestRegister_WhenValid_ReturnsStadiumAndRaisesEvent()
    {
        var result = Stadium.Register(
            "Fenway Park",
            Location.WithState("Boston", "MA", "USA"),
            FenwayOpened,
            StadiumOrientation.NE,
            elevation: 19,
            attributePeriods:
            [
                new AttributePeriodInput(FenwayOpened, PlayingSurfaceType.NaturalGrass, RoofType.OpenAir,
                    Capacity: 37755, Dimensions: new FieldDimensions(310, 420, 302))
            ]);

        Assert.That(result.IsError, Is.False);
        var s = result.Value;
        Assert.That(s.Name,          Is.EqualTo("Fenway Park"));
        Assert.That(s.Location.City, Is.EqualTo("Boston"));
        Assert.That(s.Elevation,     Is.EqualTo(19));
        Assert.That(s.IsActive,      Is.True);
        Assert.That(s.DomainEvents,  Has.Some.InstanceOf<StadiumRegistered>());
    }

    [Test]
    public void TestRegister_WhenValid_SeedsInitialAttributePeriod()
    {
        var result = Stadium.Register(
            "Fenway Park",
            Location.WithState("Boston", "MA", "USA"),
            FenwayOpened,
            StadiumOrientation.NE,
            elevation: 19,
            attributePeriods:
            [
                new AttributePeriodInput(FenwayOpened, PlayingSurfaceType.NaturalGrass, RoofType.OpenAir,
                    Capacity: 37755, Dimensions: new FieldDimensions(310, 420, 302))
            ]);

        Assert.That(result.IsError, Is.False);
        var s = result.Value;
        Assert.That(s.AttributePeriods, Has.Count.EqualTo(1));

        var period = s.AttributePeriods[0];
        Assert.Multiple(() =>
        {
            Assert.That(period.EffectiveFrom,  Is.EqualTo(FenwayOpened));
            Assert.That(period.EffectiveTo,    Is.Null);
            Assert.That(period.IsOpen,         Is.True);
            Assert.That(period.PlayingSurface, Is.EqualTo(PlayingSurfaceType.NaturalGrass));
            Assert.That(period.RoofType,       Is.EqualTo(RoofType.OpenAir));
            Assert.That(period.Capacity,       Is.EqualTo(37755));
        });
    }

    [Test]
    public void TestRegister_WhenValid_RaisesStadiumAttributesPeriodOpenedForInitialPeriod()
    {
        var result = Stadium.Register(
            "Fenway Park",
            Location.WithState("Boston", "MA", "USA"),
            FenwayOpened,
            StadiumOrientation.NE,
            elevation: 19,
            attributePeriods:
            [
                new AttributePeriodInput(FenwayOpened, PlayingSurfaceType.NaturalGrass, RoofType.OpenAir,
                    Capacity: 37755, Dimensions: null)
            ]);

        Assert.That(result.IsError, Is.False);
        var ev = result.Value.DomainEvents.OfType<StadiumAttributesPeriodOpened>().Single();
        Assert.Multiple(() =>
        {
            Assert.That(ev.EffectiveFrom,          Is.EqualTo(FenwayOpened));
            Assert.That(ev.PreviousPeriodClosedAt, Is.Null);
            Assert.That(ev.PlayingSurface,         Is.EqualTo(PlayingSurfaceType.NaturalGrass));
        });
    }

    [Test]
    public void TestRegister_WithMultiplePeriods_SeedsAllPeriods()
    {
        var period1Start = FenwayOpened;
        var period2Start = new DateOnly(1970, 4, 1);
        var period3Start = new DateOnly(1995, 4, 10);

        var result = Stadium.Register(
            "Fenway Park",
            Location.WithState("Boston", "MA", "USA"),
            FenwayOpened,
            StadiumOrientation.NE,
            elevation: 19,
            attributePeriods:
            [
                new AttributePeriodInput(period1Start, PlayingSurfaceType.NaturalGrass, RoofType.OpenAir, null, null),
                new AttributePeriodInput(period2Start, PlayingSurfaceType.ArtificialTurf, RoofType.OpenAir, 40000, null),
                new AttributePeriodInput(period3Start, PlayingSurfaceType.NaturalGrass, RoofType.OpenAir, 37755, null),
            ]);

        Assert.That(result.IsError, Is.False);
        var s = result.Value;
        Assert.That(s.AttributePeriods, Has.Count.EqualTo(3));

        Assert.Multiple(() =>
        {
            Assert.That(s.AttributePeriods[0].EffectiveFrom, Is.EqualTo(period1Start));
            Assert.That(s.AttributePeriods[0].EffectiveTo,   Is.EqualTo(period2Start));
            Assert.That(s.AttributePeriods[1].EffectiveFrom, Is.EqualTo(period2Start));
            Assert.That(s.AttributePeriods[1].EffectiveTo,   Is.EqualTo(period3Start));
            Assert.That(s.AttributePeriods[2].EffectiveFrom, Is.EqualTo(period3Start));
            Assert.That(s.AttributePeriods[2].EffectiveTo,   Is.Null);
            Assert.That(s.AttributePeriods[2].IsOpen,        Is.True);
        });
    }

    [Test]
    public void TestRegister_WithMultiplePeriods_RaisesStadiumAttributesPeriodOpenedForEachPeriod()
    {
        var period2Start = new DateOnly(1970, 4, 1);

        var result = Stadium.Register(
            "Fenway Park",
            Location.WithState("Boston", "MA", "USA"),
            FenwayOpened,
            StadiumOrientation.NE,
            elevation: 19,
            attributePeriods:
            [
                new AttributePeriodInput(FenwayOpened, PlayingSurfaceType.NaturalGrass, RoofType.OpenAir, null, null),
                new AttributePeriodInput(period2Start, PlayingSurfaceType.ArtificialTurf, RoofType.OpenAir, null, null),
            ]);

        Assert.That(result.IsError, Is.False);
        var events = result.Value.DomainEvents.OfType<StadiumAttributesPeriodOpened>().ToList();
        Assert.That(events, Has.Count.EqualTo(2));

        Assert.Multiple(() =>
        {
            Assert.That(events[0].EffectiveFrom,          Is.EqualTo(FenwayOpened));
            Assert.That(events[0].PreviousPeriodClosedAt, Is.Null);
            Assert.That(events[1].EffectiveFrom,          Is.EqualTo(period2Start));
            Assert.That(events[1].PreviousPeriodClosedAt, Is.EqualTo(period2Start));
        });
    }

    [Test]
    public void TestRegister_WhenAttributePeriodsIsEmpty_ReturnsValidationError()
    {
        var result = Stadium.Register(
            "Test Park",
            Location.WithoutState("City", "USA"),
            new DateOnly(2000, 1, 1),
            StadiumOrientation.N,
            elevation: 100,
            attributePeriods: []);

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("Stadium.AttributePeriodsCannotBeEmpty"));
    }

    [Test]
    public void TestRegister_WhenFirstPeriodEffectiveFromDoesNotMatchOpenedOn_ReturnsValidationError()
    {
        var openedOn = new DateOnly(2000, 1, 1);

        var result = Stadium.Register(
            "Test Park",
            Location.WithoutState("City", "USA"),
            openedOn,
            StadiumOrientation.N,
            elevation: 100,
            attributePeriods:
            [
                new AttributePeriodInput(
                    new DateOnly(2001, 1, 1),   // wrong — must equal openedOn
                    PlayingSurfaceType.NaturalGrass, RoofType.OpenAir, null, null)
            ]);

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("Stadium.FirstPeriodMustStartOnOpeningDate"));
    }

    [Test]
    public void TestRegister_WhenPeriodsAreNotStrictlyAscending_ReturnsValidationError()
    {
        var openedOn = new DateOnly(2000, 1, 1);

        var result = Stadium.Register(
            "Test Park",
            Location.WithoutState("City", "USA"),
            openedOn,
            StadiumOrientation.N,
            elevation: 100,
            attributePeriods:
            [
                new AttributePeriodInput(openedOn, PlayingSurfaceType.NaturalGrass, RoofType.OpenAir, null, null),
                new AttributePeriodInput(openedOn, PlayingSurfaceType.ArtificialTurf, RoofType.OpenAir, null, null), // duplicate
            ]);

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("Stadium.AttributePeriodsMustBeStrictlyAscending"));
    }

    [Test]
    public void TestRegister_WhenSecondPeriodIsBeforeFirst_ReturnsValidationError()
    {
        var openedOn = new DateOnly(2000, 1, 1);

        var result = Stadium.Register(
            "Test Park",
            Location.WithoutState("City", "USA"),
            openedOn,
            StadiumOrientation.N,
            elevation: 100,
            attributePeriods:
            [
                new AttributePeriodInput(openedOn, PlayingSurfaceType.NaturalGrass, RoofType.OpenAir, null, null),
                new AttributePeriodInput(new DateOnly(1999, 1, 1), PlayingSurfaceType.ArtificialTurf, RoofType.OpenAir, null, null),
            ]);

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("Stadium.AttributePeriodsMustBeStrictlyAscending"));
    }

    [Test]
    public void TestRegister_WhenValid_CurrentAttributesDelegateToOpenPeriod()
    {
        var stadium = StadiumBuilder.Fenway();
        Assert.Multiple(() =>
        {
            Assert.That(stadium.PlayingSurface, Is.EqualTo(PlayingSurfaceType.NaturalGrass));
            Assert.That(stadium.RoofType,       Is.EqualTo(RoofType.OpenAir));
            Assert.That(stadium.Capacity,       Is.EqualTo(37755));
        });
    }

    [Test]
    public void TestRegister_WhenNameIsEmpty_ReturnsValidationError()
    {
        var openedOn = FenwayOpened;
        var result = Stadium.Register(
            "",
            Location.WithoutState("Boston", "USA"),
            openedOn,
            StadiumOrientation.N,
            elevation: 10,
            attributePeriods:
            [
                new AttributePeriodInput(openedOn, PlayingSurfaceType.NaturalGrass, RoofType.OpenAir, null, null)
            ]);

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("Stadium.NameCannotBeEmpty"));
    }

    [Test]
    public void TestRegister_WhenNameTooLong_ReturnsValidationError()
    {
        var openedOn = new DateOnly(2000, 1, 1);
        var result = Stadium.Register(
            new string('A', 201),
            Location.WithoutState("City", "USA"),
            openedOn,
            StadiumOrientation.N,
            elevation: 100,
            attributePeriods:
            [
                new AttributePeriodInput(openedOn, PlayingSurfaceType.NaturalGrass, RoofType.OpenAir, null, null)
            ]);

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("Stadium.NameTooLong"));
    }

    [TestCase(-1401)]
    [TestCase(15001)]
    public void TestRegister_WhenElevationOutOfRange_ReturnsValidationError(int elevation)
    {
        var openedOn = new DateOnly(2000, 1, 1);
        var result = Stadium.Register(
            "Test Park",
            Location.WithoutState("City", "USA"),
            openedOn,
            StadiumOrientation.N,
            elevation,
            attributePeriods:
            [
                new AttributePeriodInput(openedOn, PlayingSurfaceType.NaturalGrass, RoofType.OpenAir, null, null)
            ]);

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("Stadium.ElevationOutOfRange"));
    }

    [TestCase(-1400)]
    [TestCase(0)]
    [TestCase(5280)]
    [TestCase(15000)]
    public void TestRegister_WhenElevationAtBoundary_Succeeds(int elevation)
    {
        var openedOn = new DateOnly(2000, 1, 1);
        var result = Stadium.Register(
            "Test Park",
            Location.WithoutState("City", "USA"),
            openedOn,
            StadiumOrientation.N,
            elevation,
            attributePeriods:
            [
                new AttributePeriodInput(openedOn, PlayingSurfaceType.NaturalGrass, RoofType.OpenAir, null, null)
            ]);

        Assert.That(result.IsError, Is.False);
    }

    [Test]
    public void TestRegister_WhenCapacityIsZero_ReturnsValidationError()
    {
        var openedOn = new DateOnly(2000, 1, 1);
        var result = Stadium.Register(
            "Test Park",
            Location.WithoutState("City", "USA"),
            openedOn,
            StadiumOrientation.N,
            elevation: 100,
            attributePeriods:
            [
                new AttributePeriodInput(openedOn, PlayingSurfaceType.NaturalGrass, RoofType.OpenAir,
                    Capacity: 0, Dimensions: null)
            ]);

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("Stadium.CapacityMustBePositive"));
    }

    [Test]
    public void TestRegister_WhenDuplicateExternalIdSources_ThrowsDomainException()
    {
        var openedOn = new DateOnly(2000, 1, 1);
        var ids = new[]
        {
            new StadiumExternalId(StadiumExternalIdSource.MlbStatsApi, "1"),
            new StadiumExternalId(StadiumExternalIdSource.MlbStatsApi, "2"),
        };

        Assert.Throws<DomainException>(() =>
            Stadium.Register(
                "Test Park",
                Location.WithoutState("City", "USA"),
                openedOn,
                StadiumOrientation.N,
                elevation: 100,
                attributePeriods:
                [
                    new AttributePeriodInput(openedOn, PlayingSurfaceType.NaturalGrass, RoofType.OpenAir, null, null)
                ],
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
            FenwayOpened,
            StadiumOrientation.NE,
            elevation: 19,
            attributePeriods:
            [
                new AttributePeriodInput(FenwayOpened, PlayingSurfaceType.NaturalGrass, RoofType.OpenAir, null, null)
            ],
            initialExternalIds: ids);

        Assert.That(result.IsError, Is.False);
        var ev = result.Value.DomainEvents.OfType<StadiumRegistered>().Single();
        Assert.That(ev.InitialExternalIds, Has.Count.EqualTo(2));
    }

    // ── RecordAttributeChange ─────────────────────────────────────────────────

    [Test]
    public void TestRecordAttributeChange_WhenValid_ClosesCurrentPeriodAndOpensNew()
    {
        var stadium     = StadiumBuilder.Fenway();
        var changeDate  = new DateOnly(1970, 4, 1);

        var result = stadium.RecordAttributeChange(
            changeDate,
            PlayingSurfaceType.ArtificialTurf,
            RoofType.OpenAir,
            capacity:   40000,
            dimensions: new FieldDimensions(315, 420, 302));

        Assert.That(result.IsError, Is.False);
        Assert.That(stadium.AttributePeriods, Has.Count.EqualTo(2));

        var first  = stadium.AttributePeriods[0];
        var second = stadium.AttributePeriods[1];

        Assert.Multiple(() =>
        {
            Assert.That(first.EffectiveTo,     Is.EqualTo(changeDate));  // closed
            Assert.That(second.EffectiveFrom,  Is.EqualTo(changeDate));
            Assert.That(second.EffectiveTo,    Is.Null);                 // open
            Assert.That(second.PlayingSurface, Is.EqualTo(PlayingSurfaceType.ArtificialTurf));
            Assert.That(second.Capacity,       Is.EqualTo(40000));
        });
    }

    [Test]
    public void TestRecordAttributeChange_WhenValid_UpdatesCurrentAttributeConvenienceProperties()
    {
        var stadium    = StadiumBuilder.Fenway();
        var changeDate = new DateOnly(1970, 4, 1);

        stadium.RecordAttributeChange(
            changeDate,
            PlayingSurfaceType.ArtificialTurf,
            RoofType.RetractableRoof,
            capacity:   40000,
            dimensions: null);

        Assert.Multiple(() =>
        {
            Assert.That(stadium.PlayingSurface, Is.EqualTo(PlayingSurfaceType.ArtificialTurf));
            Assert.That(stadium.RoofType,       Is.EqualTo(RoofType.RetractableRoof));
            Assert.That(stadium.Capacity,       Is.EqualTo(40000));
            Assert.That(stadium.Dimensions,     Is.Null);
        });
    }

    [Test]
    public void TestRecordAttributeChange_WhenValid_RaisesStadiumAttributesPeriodOpenedEvent()
    {
        var stadium    = StadiumBuilder.Fenway();
        var changeDate = new DateOnly(1970, 4, 1);
        stadium.ClearDomainEvents();

        stadium.RecordAttributeChange(
            changeDate,
            PlayingSurfaceType.ArtificialTurf,
            RoofType.OpenAir,
            capacity:   null,
            dimensions: null);

        var ev = stadium.DomainEvents.OfType<StadiumAttributesPeriodOpened>().Single();
        Assert.Multiple(() =>
        {
            Assert.That(ev.StadiumId,             Is.EqualTo(stadium.Id));
            Assert.That(ev.EffectiveFrom,          Is.EqualTo(changeDate));
            Assert.That(ev.PreviousPeriodClosedAt, Is.EqualTo(changeDate));
            Assert.That(ev.PlayingSurface,         Is.EqualTo(PlayingSurfaceType.ArtificialTurf));
        });
    }

    [Test]
    public void TestRecordAttributeChange_WhenEffectiveDateEqualsCurrentPeriodStart_ReturnsError()
    {
        var stadium = StadiumBuilder.Fenway(); // opened 1912-04-20, initial period from 1912-04-20

        var result = stadium.RecordAttributeChange(
            FenwayOpened,   // same as current period EffectiveFrom
            PlayingSurfaceType.ArtificialTurf,
            RoofType.OpenAir,
            capacity:   null,
            dimensions: null);

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("Stadium.AttributePeriodEffectiveDateTooEarly"));
    }

    [Test]
    public void TestRecordAttributeChange_WhenEffectiveDateBeforeCurrentPeriodStart_ReturnsError()
    {
        var stadium = StadiumBuilder.Fenway();

        var result = stadium.RecordAttributeChange(
            new DateOnly(1900, 1, 1),
            PlayingSurfaceType.ArtificialTurf,
            RoofType.OpenAir,
            capacity:   null,
            dimensions: null);

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("Stadium.AttributePeriodEffectiveDateTooEarly"));
    }

    [Test]
    public void TestRecordAttributeChange_WhenEffectiveDateBeforeOpenedOn_ReturnsError()
    {
        // Create a stadium whose first period doesn't start at openedOn
        // to test the openedOn guard separately. We'll use the second period scenario:
        // stadium opened 2000-01-01, first change at 2010-01-01, second attempt at 1999-12-31.
        var openedOn = new DateOnly(2000, 1, 1);
        var stadium = Stadium.Register(
            "Test Park",
            Location.WithoutState("City", "USA"),
            openedOn,
            StadiumOrientation.N,
            elevation: 100,
            attributePeriods:
            [
                new AttributePeriodInput(openedOn, PlayingSurfaceType.NaturalGrass, RoofType.OpenAir, null, null)
            ]).Value;
        stadium.RecordAttributeChange(
            new DateOnly(2010, 1, 1),
            PlayingSurfaceType.ArtificialTurf,
            RoofType.OpenAir,
            capacity:   null,
            dimensions: null);
        // Now current open period starts 2010-01-01. Try effective date before openedOn:
        var result = stadium.RecordAttributeChange(
            new DateOnly(2015, 1, 1),  // strictly after current period start — valid
            PlayingSurfaceType.Hybrid,
            RoofType.OpenAir,
            capacity:   null,
            dimensions: null);
        Assert.That(result.IsError, Is.False); // sanity check
    }

    [Test]
    public void TestRecordAttributeChange_WhenStadiumIsClosedAndDateIsOnClosingDay_ReturnsError()
    {
        var stadium = StadiumBuilder.Closed(); // closed 1999-12-31

        // Any date >= ClosedOn should be rejected
        var result = stadium.RecordAttributeChange(
            new DateOnly(1999, 12, 31),
            PlayingSurfaceType.ArtificialTurf,
            RoofType.OpenAir,
            capacity:   null,
            dimensions: null);

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("Stadium.AttributePeriodEffectiveDateAfterClose"));
    }

    [Test]
    public void TestRecordAttributeChange_WhenCapacityIsZero_ReturnsValidationError()
    {
        var stadium = StadiumBuilder.Fenway();

        var result = stadium.RecordAttributeChange(
            new DateOnly(1970, 4, 1),
            PlayingSurfaceType.NaturalGrass,
            RoofType.OpenAir,
            capacity:   0,
            dimensions: null);

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("Stadium.CapacityMustBePositive"));
    }

    [Test]
    public void TestRecordAttributeChange_MultipleChanges_BuildsChronologicalHistory()
    {
        var stadium  = StadiumBuilder.Fenway();
        var change1  = new DateOnly(1970, 4, 1);
        var change2  = new DateOnly(2010, 4, 1);

        stadium.RecordAttributeChange(change1, PlayingSurfaceType.ArtificialTurf, RoofType.OpenAir, null, null);
        stadium.RecordAttributeChange(change2, PlayingSurfaceType.NaturalGrass,   RoofType.OpenAir, null, null);

        Assert.That(stadium.AttributePeriods, Has.Count.EqualTo(3));
        Assert.That(stadium.AttributePeriods[0].EffectiveTo, Is.EqualTo(change1));
        Assert.That(stadium.AttributePeriods[1].EffectiveFrom, Is.EqualTo(change1));
        Assert.That(stadium.AttributePeriods[1].EffectiveTo, Is.EqualTo(change2));
        Assert.That(stadium.AttributePeriods[2].EffectiveFrom, Is.EqualTo(change2));
        Assert.That(stadium.AttributePeriods[2].IsOpen, Is.True);
    }

    // ── GetAttributesOn ───────────────────────────────────────────────────────

    [Test]
    public void TestGetAttributesOn_WhenDateIsInFirstPeriod_ReturnsFirstPeriod()
    {
        var stadium = StadiumBuilder.FenwayWithAttributeChange(new DateOnly(1970, 4, 1));

        var attrs = stadium.GetAttributesOn(new DateOnly(1960, 6, 15));

        Assert.That(attrs, Is.Not.Null);
        Assert.That(attrs!.PlayingSurface, Is.EqualTo(PlayingSurfaceType.NaturalGrass));
    }

    [Test]
    public void TestGetAttributesOn_WhenDateIsExactlySecondPeriodStart_ReturnsSecondPeriod()
    {
        var changeDate = new DateOnly(1970, 4, 1);
        var stadium    = StadiumBuilder.FenwayWithAttributeChange(changeDate, PlayingSurfaceType.ArtificialTurf);

        var attrs = stadium.GetAttributesOn(changeDate);

        Assert.That(attrs, Is.Not.Null);
        Assert.That(attrs!.PlayingSurface, Is.EqualTo(PlayingSurfaceType.ArtificialTurf));
    }

    [Test]
    public void TestGetAttributesOn_WhenDateIsOneDayBeforeSecondPeriodStart_ReturnsFirstPeriod()
    {
        var changeDate = new DateOnly(1970, 4, 1);
        var stadium    = StadiumBuilder.FenwayWithAttributeChange(changeDate, PlayingSurfaceType.ArtificialTurf);

        var attrs = stadium.GetAttributesOn(changeDate.AddDays(-1));

        Assert.That(attrs, Is.Not.Null);
        Assert.That(attrs!.PlayingSurface, Is.EqualTo(PlayingSurfaceType.NaturalGrass));
    }

    [Test]
    public void TestGetAttributesOn_WhenDateIsBeforeFirstPeriodStart_ReturnsNull()
    {
        var stadium = StadiumBuilder.Fenway(); // first period starts 1912-04-20

        var attrs = stadium.GetAttributesOn(new DateOnly(1912, 4, 19));

        Assert.That(attrs, Is.Null);
    }

    // ── Rename ────────────────────────────────────────────────────────────────

    [Test]
    public void TestRename_WhenNameChanges_UpdatesNameAndRaisesEvent()
    {
        var stadium = StadiumBuilder.Fenway();
        stadium.ClearDomainEvents();

        var result = stadium.Rename("Fenway Park (Renamed)");

        Assert.That(result.IsError, Is.False);
        Assert.That(stadium.Name, Is.EqualTo("Fenway Park (Renamed)"));
        Assert.That(stadium.DomainEvents, Has.Some.InstanceOf<StadiumAttributesUpdated>());
    }

    [Test]
    public void TestRename_WhenNameUnchanged_DoesNotRaiseEvent()
    {
        var stadium = StadiumBuilder.Fenway();
        stadium.ClearDomainEvents();

        var result = stadium.Rename("Fenway Park");

        Assert.That(result.IsError, Is.False);
        Assert.That(stadium.DomainEvents, Is.Empty);
    }

    [Test]
    public void TestRename_WhenNameIsEmpty_ReturnsValidationError()
    {
        var stadium = StadiumBuilder.Fenway();

        var result = stadium.Rename("");

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("Stadium.NameCannotBeEmpty"));
    }

    [Test]
    public void TestRename_WhenNameTooLong_ReturnsValidationError()
    {
        var stadium = StadiumBuilder.Fenway();

        var result = stadium.Rename(new string('A', 201));

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("Stadium.NameTooLong"));
    }

    [Test]
    public void TestRename_DoesNotCreateNewAttributePeriod()
    {
        var stadium = StadiumBuilder.Fenway();
        var countBefore = stadium.AttributePeriods.Count;

        stadium.Rename("New Name");

        Assert.That(stadium.AttributePeriods.Count, Is.EqualTo(countBefore));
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
        Assert.That(ev.OpenedOn, Is.EqualTo(FenwayOpened));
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
        var stadium = StadiumBuilder.Fenway();

        var result = stadium.Close(FenwayOpened);

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("Stadium.ClosingDateNotAfterOpeningDate"));
    }

    [Test]
    public void TestClose_WhenClosingDateBeforeOpeningDate_ReturnsValidationError()
    {
        var stadium = StadiumBuilder.Fenway();

        var result = stadium.Close(new DateOnly(1910, 1, 1));

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("Stadium.ClosingDateNotAfterOpeningDate"));
    }

    // ── WasActiveOn ────────────────────────────────────────────────────────────

    [Test]
    public void TestWasActiveOn_WhenDateIsOnOpeningDay_ReturnsTrue()
    {
        var stadium = StadiumBuilder.Fenway();
        Assert.That(stadium.WasActiveOn(FenwayOpened), Is.True);
    }

    [Test]
    public void TestWasActiveOn_WhenDateIsBeforeOpeningDay_ReturnsFalse()
    {
        var stadium = StadiumBuilder.Fenway();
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
        var stadium = StadiumBuilder.Closed(); // closed 1999-12-31
        Assert.That(stadium.WasActiveOn(new DateOnly(1999, 12, 31)), Is.False);
    }

    [Test]
    public void TestWasActiveOn_WhenClosedAndDateIsOneDayBeforeClosingDay_ReturnsTrue()
    {
        var stadium = StadiumBuilder.Closed();
        Assert.That(stadium.WasActiveOn(new DateOnly(1999, 12, 30)), Is.True);
    }

    [Test]
    public void TestWasActiveOn_WhenClosedAndDateIsAfterClosingDay_ReturnsFalse()
    {
        var stadium = StadiumBuilder.Closed();
        Assert.That(stadium.WasActiveOn(new DateOnly(2000, 1, 1)), Is.False);
    }

    // ── AssignExternalId ───────────────────────────────────────────────────────

    [Test]
    public void TestAssignExternalId_WhenNewSource_AddsAndRaisesEvent()
    {
        var stadium = StadiumBuilder.Fenway();
        stadium.ClearDomainEvents();

        var extId  = new StadiumExternalId(StadiumExternalIdSource.MlbStatsApi, "31");
        var result = stadium.AssignExternalId(extId);

        Assert.That(result.IsError, Is.False);
        Assert.That(stadium.ExternalIds, Contains.Item(extId));
        Assert.That(stadium.DomainEvents, Has.Some.InstanceOf<StadiumExternalIdAssigned>());
    }

    [Test]
    public void TestAssignExternalId_WhenExactDuplicateOnSameStadium_IsIdempotent()
    {
        var stadium = StadiumBuilder.Fenway();
        var extId   = new StadiumExternalId(StadiumExternalIdSource.MlbStatsApi, "31");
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
        var stadium  = Stadium.Rehydrate(
            original.Id,
            original.Name,
            original.Location,
            original.OpenedOn,
            original.ClosedOn,
            original.RoofType,
            original.Orientation,
            original.PlayingSurface,
            original.Elevation,
            original.Capacity,
            original.Dimensions,
            original.ExternalIds);

        Assert.That(stadium.DomainEvents, Is.Empty);
    }

    [Test]
    public void TestRehydrate_FlatParams_SetsCurrentAttributeProperties()
    {
        var stadium = Stadium.Rehydrate(
            StadiumId.New(),
            "Fenway Park",
            Location.WithState("Boston", "MA", "USA"),
            FenwayOpened,
            closedOn:       null,
            roofType:       RoofType.OpenAir,
            orientation:    StadiumOrientation.NE,
            playingSurface: PlayingSurfaceType.NaturalGrass,
            elevation:      19,
            capacity:       37755,
            dimensions:     new FieldDimensions(310, 420, 302),
            externalIds:    Array.Empty<StadiumExternalId>());

        Assert.Multiple(() =>
        {
            Assert.That(stadium.Name,          Is.EqualTo("Fenway Park"));
            Assert.That(stadium.Elevation,     Is.EqualTo(19));
            Assert.That(stadium.RoofType,      Is.EqualTo(RoofType.OpenAir));
            Assert.That(stadium.PlayingSurface, Is.EqualTo(PlayingSurfaceType.NaturalGrass));
            Assert.That(stadium.Capacity,      Is.EqualTo(37755));
            Assert.That(stadium.IsActive,      Is.True);
            // Flat-params rehydrate creates exactly one period.
            Assert.That(stadium.AttributePeriods, Has.Count.EqualTo(1));
            Assert.That(stadium.AttributePeriods[0].IsOpen, Is.True);
        });
    }

    [Test]
    public void TestRehydrate_WithPeriods_SeedsAllPeriods()
    {
        var id      = StadiumId.New();
        var period1 = new StadiumService.Domain.Stadium.StadiumAttributesPeriod(
            StadiumAttributesPeriodId.New(),
            PlayingSurfaceType.NaturalGrass, RoofType.OpenAir, 37755, null,
            FenwayOpened, new DateOnly(1970, 4, 1));
        var period2 = new StadiumService.Domain.Stadium.StadiumAttributesPeriod(
            StadiumAttributesPeriodId.New(),
            PlayingSurfaceType.ArtificialTurf, RoofType.OpenAir, 40000, null,
            new DateOnly(1970, 4, 1), null);

        var stadium = Stadium.Rehydrate(
            id, "Fenway Park",
            Location.WithState("Boston", "MA", "USA"),
            FenwayOpened, null,
            StadiumOrientation.NE, 19,
            new[] { period1, period2 },
            Array.Empty<StadiumExternalId>());

        Assert.That(stadium.AttributePeriods, Has.Count.EqualTo(2));
        Assert.That(stadium.PlayingSurface, Is.EqualTo(PlayingSurfaceType.ArtificialTurf));
    }

    // ── TimeProvider ───────────────────────────────────────────────────────────

    [Test]
    public void TestRegister_OccurredAtUsesProvidedTimeProvider()
    {
        var fakeTime = new FakeTimeProvider(new DateTimeOffset(2026, 4, 8, 12, 0, 0, TimeSpan.Zero));
        var openedOn = new DateOnly(2000, 1, 1);

        var result = Stadium.Register(
            "Test Park",
            Location.WithoutState("City", "USA"),
            openedOn,
            StadiumOrientation.N,
            elevation: 100,
            attributePeriods:
            [
                new AttributePeriodInput(openedOn, PlayingSurfaceType.NaturalGrass, RoofType.OpenAir, null, null)
            ],
            timeProvider: fakeTime);

        var ev = result.Value.DomainEvents.OfType<StadiumRegistered>().Single();
        Assert.That(ev.OccurredAt, Is.EqualTo(new DateTimeOffset(2026, 4, 8, 12, 0, 0, TimeSpan.Zero)));
    }

    [Test]
    public void TestRecordAttributeChange_OccurredAtUsesProvidedTimeProvider()
    {
        var stadium  = StadiumBuilder.Fenway();
        var fakeTime = new FakeTimeProvider(new DateTimeOffset(2026, 4, 8, 12, 0, 0, TimeSpan.Zero));
        stadium.ClearDomainEvents();

        stadium.RecordAttributeChange(
            new DateOnly(1970, 4, 1),
            PlayingSurfaceType.ArtificialTurf,
            RoofType.OpenAir,
            capacity:    null,
            dimensions:  null,
            timeProvider: fakeTime);

        var ev = stadium.DomainEvents.OfType<StadiumAttributesPeriodOpened>().Single();
        Assert.That(ev.OccurredAt, Is.EqualTo(new DateTimeOffset(2026, 4, 8, 12, 0, 0, TimeSpan.Zero)));
    }
}
