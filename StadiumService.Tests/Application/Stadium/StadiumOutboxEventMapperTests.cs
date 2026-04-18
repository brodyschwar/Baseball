using StadiumService.Application.Mappers;
using StadiumService.Domain.Enums;
using StadiumService.Domain.Events;
using StadiumService.Domain.ValueObjects;
using Contract = Baseball.Contracts.Stadium.Events;
using RoofType = StadiumService.Domain.Enums.RoofType;

namespace StadiumServiceTests.Application.Stadium;

[TestFixture]
public class StadiumOutboxEventMapperTests
{
    private StadiumOutboxEventMapper _sut = null!;

    private static readonly StadiumId   SomeStadiumId   = StadiumId.New();
    private static readonly DateTimeOffset Now           = DateTimeOffset.UtcNow;
    private static readonly Location      SomeLocation   = Location.WithState("Boston", "MA", "USA");
    private static readonly FieldDimensions SomeDims     = new(310, 420, 302, 380, 380);

    [SetUp]
    public void SetUp() => _sut = new StadiumOutboxEventMapper();

    // ── StadiumRegistered ─────────────────────────────────────────────────────

    [Test]
    public void ToContract_StadiumRegistered_ReturnsCorrectContractType()
    {
        var @event = BuildRegisteredEvent();
        var result = _sut.ToContract(@event);
        Assert.That(result, Is.InstanceOf<Contract.StadiumRegistered>());
    }

    [Test]
    public void ToContract_StadiumRegistered_MapsStadiumId()
    {
        var @event = BuildRegisteredEvent();
        var contract = (Contract.StadiumRegistered)_sut.ToContract(@event);
        Assert.That(contract.StadiumId, Is.EqualTo(SomeStadiumId.Value));
    }

    [Test]
    public void ToContract_StadiumRegistered_MapsScalarFields()
    {
        var @event = BuildRegisteredEvent();
        var contract = (Contract.StadiumRegistered)_sut.ToContract(@event);

        Assert.Multiple(() =>
        {
            Assert.That(contract.Name,           Is.EqualTo("Fenway Park"));
            Assert.That(contract.OpenedOn,       Is.EqualTo(new DateOnly(1912, 4, 20)));
            Assert.That(contract.Elevation,      Is.EqualTo(19));
            Assert.That(contract.Capacity,       Is.EqualTo(37755));
            Assert.That(contract.OccurredAt,     Is.EqualTo(Now));
        });
    }

    [Test]
    public void ToContract_StadiumRegistered_MapsEnums()
    {
        var @event = BuildRegisteredEvent();
        var contract = (Contract.StadiumRegistered)_sut.ToContract(@event);

        Assert.Multiple(() =>
        {
            Assert.That((int)contract.Type,           Is.EqualTo((int)RoofType.OpenAir));
            Assert.That((int)contract.Orientation,    Is.EqualTo((int)StadiumOrientation.NE));
            Assert.That((int)contract.PlayingSurface, Is.EqualTo((int)PlayingSurfaceType.NaturalGrass));
        });
    }

    [Test]
    public void ToContract_StadiumRegistered_MapsLocation()
    {
        var @event = BuildRegisteredEvent();
        var contract = (Contract.StadiumRegistered)_sut.ToContract(@event);

        Assert.Multiple(() =>
        {
            Assert.That(contract.Location.City,    Is.EqualTo("Boston"));
            Assert.That(contract.Location.Country, Is.EqualTo("USA"));
            Assert.That(contract.Location.State,   Is.EqualTo("MA"));
        });
    }

    [Test]
    public void ToContract_StadiumRegistered_MapsDimensions()
    {
        var @event = BuildRegisteredEvent();
        var contract = (Contract.StadiumRegistered)_sut.ToContract(@event);

        Assert.That(contract.Dimensions, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(contract.Dimensions!.LeftField,   Is.EqualTo(310));
            Assert.That(contract.Dimensions.Center,       Is.EqualTo(420));
            Assert.That(contract.Dimensions.RightField,   Is.EqualTo(302));
            Assert.That(contract.Dimensions.LeftCenter,   Is.EqualTo(380));
            Assert.That(contract.Dimensions.RightCenter,  Is.EqualTo(380));
        });
    }

    [Test]
    public void ToContract_StadiumRegistered_NullDimensions_MapsToNull()
    {
        var @event = new StadiumRegistered(
            StadiumId:          SomeStadiumId,
            Name:               "Fenway Park",
            Location:           SomeLocation,
            OpenedOn:           new DateOnly(1912, 4, 20),
            RoofType:           RoofType.OpenAir,
            Orientation:        StadiumOrientation.NE,
            PlayingSurface:     PlayingSurfaceType.NaturalGrass,
            Elevation:          19,
            Capacity:           37755,
            Dimensions:         null,
            InitialExternalIds: Array.Empty<StadiumExternalId>(),
            OccurredAt:         Now);

        var contract = (Contract.StadiumRegistered)_sut.ToContract(@event);
        Assert.That(contract.Dimensions, Is.Null);
    }

    [Test]
    public void ToContract_StadiumRegistered_MapsInitialExternalIds()
    {
        var externalIds = new List<StadiumExternalId>
        {
            new(StadiumExternalIdSource.MlbStatsApi, "1"),
            new(StadiumExternalIdSource.Retrosheet,  "BOS07")
        };
        var @event = BuildRegisteredEvent(externalIds: externalIds);
        var contract = (Contract.StadiumRegistered)_sut.ToContract(@event);

        Assert.That(contract.InitialExternalIds, Has.Count.EqualTo(2));
        Assert.Multiple(() =>
        {
            Assert.That((int)contract.InitialExternalIds[0].Source, Is.EqualTo((int)StadiumExternalIdSource.MlbStatsApi));
            Assert.That(contract.InitialExternalIds[0].Value,       Is.EqualTo("1"));
            Assert.That((int)contract.InitialExternalIds[1].Source, Is.EqualTo((int)StadiumExternalIdSource.Retrosheet));
            Assert.That(contract.InitialExternalIds[1].Value,       Is.EqualTo("BOS07"));
        });
    }

    [Test]
    public void ToContract_StadiumRegistered_NullableCapacity_IsPreserved()
    {
        var @event = BuildRegisteredEvent(capacity: null);
        var contract = (Contract.StadiumRegistered)_sut.ToContract(@event);
        Assert.That(contract.Capacity, Is.Null);
    }

    // ── StadiumAttributesUpdated ──────────────────────────────────────────────

    [Test]
    public void ToContract_StadiumAttributesUpdated_ReturnsCorrectContractType()
    {
        var @event = BuildAttributesUpdatedEvent();
        var result = _sut.ToContract(@event);
        Assert.That(result, Is.InstanceOf<Contract.StadiumAttributesUpdated>());
    }

    [Test]
    public void ToContract_StadiumAttributesUpdated_MapsOldAndNewValues()
    {
        var oldDims = new FieldDimensions(310, 420, 302);
        var newDims = new FieldDimensions(315, 420, 302);

        var @event = new StadiumAttributesUpdated(
            StadiumId:         SomeStadiumId,
            OldName:           "Old Name",
            NewName:           "New Name",
            OldPlayingSurface: PlayingSurfaceType.NaturalGrass,
            NewPlayingSurface: PlayingSurfaceType.ArtificialTurf,
            OldCapacity:       37000,
            NewCapacity:       39000,
            OldDimensions:     oldDims,
            NewDimensions:     newDims,
            OccurredAt:        Now);

        var contract = (Contract.StadiumAttributesUpdated)_sut.ToContract(@event);

        Assert.Multiple(() =>
        {
            Assert.That(contract.StadiumId,  Is.EqualTo(SomeStadiumId.Value));
            Assert.That(contract.OldName,    Is.EqualTo("Old Name"));
            Assert.That(contract.NewName,    Is.EqualTo("New Name"));
            Assert.That((int)contract.OldPlayingSurface, Is.EqualTo((int)PlayingSurfaceType.NaturalGrass));
            Assert.That((int)contract.NewPlayingSurface, Is.EqualTo((int)PlayingSurfaceType.ArtificialTurf));
            Assert.That(contract.OldCapacity, Is.EqualTo(37000));
            Assert.That(contract.NewCapacity, Is.EqualTo(39000));
            Assert.That(contract.OccurredAt,  Is.EqualTo(Now));
        });
    }

    [Test]
    public void ToContract_StadiumAttributesUpdated_NullDimensions_AreMappedToNull()
    {
        var @event = new StadiumAttributesUpdated(
            StadiumId:         SomeStadiumId,
            OldName:           "Name",
            NewName:           "Name",
            OldPlayingSurface: PlayingSurfaceType.NaturalGrass,
            NewPlayingSurface: PlayingSurfaceType.NaturalGrass,
            OldCapacity:       null,
            NewCapacity:       null,
            OldDimensions:     null,
            NewDimensions:     null,
            OccurredAt:        Now);

        var contract = (Contract.StadiumAttributesUpdated)_sut.ToContract(@event);

        Assert.Multiple(() =>
        {
            Assert.That(contract.OldDimensions, Is.Null);
            Assert.That(contract.NewDimensions, Is.Null);
            Assert.That(contract.OldCapacity,   Is.Null);
            Assert.That(contract.NewCapacity,   Is.Null);
        });
    }

    // ── StadiumClosed ─────────────────────────────────────────────────────────

    [Test]
    public void ToContract_StadiumClosed_ReturnsCorrectContractType()
    {
        var @event = new StadiumClosed(
            StadiumId:  SomeStadiumId,
            ClosedOn:   new DateOnly(2019, 9, 25),
            OpenedOn:   new DateOnly(1912, 4, 20),
            OccurredAt: Now);

        var result = _sut.ToContract(@event);
        Assert.That(result, Is.InstanceOf<Contract.StadiumClosed>());
    }

    [Test]
    public void ToContract_StadiumClosed_MapsAllFields()
    {
        var openedOn = new DateOnly(1912, 4, 20);
        var closedOn = new DateOnly(2019, 9, 25);

        var @event = new StadiumClosed(
            StadiumId:  SomeStadiumId,
            ClosedOn:   closedOn,
            OpenedOn:   openedOn,
            OccurredAt: Now);

        var contract = (Contract.StadiumClosed)_sut.ToContract(@event);

        Assert.Multiple(() =>
        {
            Assert.That(contract.StadiumId,  Is.EqualTo(SomeStadiumId.Value));
            Assert.That(contract.ClosedOn,   Is.EqualTo(closedOn));
            Assert.That(contract.OpenedOn,   Is.EqualTo(openedOn));
            Assert.That(contract.OccurredAt, Is.EqualTo(Now));
        });
    }

    // ── StadiumExternalIdAssigned ─────────────────────────────────────────────

    [Test]
    public void ToContract_StadiumExternalIdAssigned_ReturnsCorrectContractType()
    {
        var @event = new StadiumExternalIdAssigned(
            SomeStadiumId, StadiumExternalIdSource.MlbStatsApi, "31", Now);

        var result = _sut.ToContract(@event);
        Assert.That(result, Is.InstanceOf<Contract.StadiumExternalIdAssigned>());
    }

    [Test]
    public void ToContract_StadiumExternalIdAssigned_MapsAllFields()
    {
        var @event = new StadiumExternalIdAssigned(
            SomeStadiumId, StadiumExternalIdSource.Retrosheet, "BOS07", Now);

        var contract = (Contract.StadiumExternalIdAssigned)_sut.ToContract(@event);

        Assert.Multiple(() =>
        {
            Assert.That(contract.StadiumId,  Is.EqualTo(SomeStadiumId.Value));
            Assert.That((int)contract.Source, Is.EqualTo((int)StadiumExternalIdSource.Retrosheet));
            Assert.That(contract.Value,       Is.EqualTo("BOS07"));
            Assert.That(contract.OccurredAt,  Is.EqualTo(Now));
        });
    }

    // ── StadiumExternalIdRemoved ──────────────────────────────────────────────

    [Test]
    public void ToContract_StadiumExternalIdRemoved_ReturnsCorrectContractType()
    {
        var @event = new StadiumExternalIdRemoved(
            SomeStadiumId, StadiumExternalIdSource.MlbStatsApi, "31", Now);

        var result = _sut.ToContract(@event);
        Assert.That(result, Is.InstanceOf<Contract.StadiumExternalIdRemoved>());
    }

    [Test]
    public void ToContract_StadiumExternalIdRemoved_MapsAllFields()
    {
        var @event = new StadiumExternalIdRemoved(
            SomeStadiumId, StadiumExternalIdSource.MlbStatsApi, "31", Now);

        var contract = (Contract.StadiumExternalIdRemoved)_sut.ToContract(@event);

        Assert.Multiple(() =>
        {
            Assert.That(contract.StadiumId,    Is.EqualTo(SomeStadiumId.Value));
            Assert.That((int)contract.Source,  Is.EqualTo((int)StadiumExternalIdSource.MlbStatsApi));
            Assert.That(contract.RemovedValue, Is.EqualTo("31"));
            Assert.That(contract.OccurredAt,   Is.EqualTo(Now));
        });
    }

    // ── StadiumAttributesPeriodOpened ─────────────────────────────────────────

    [Test]
    public void ToContract_StadiumAttributesPeriodOpened_ReturnsCorrectContractType()
    {
        var @event = BuildPeriodOpenedEvent();
        var result = _sut.ToContract(@event);
        Assert.That(result, Is.InstanceOf<Contract.StadiumAttributesPeriodOpened>());
    }

    [Test]
    public void ToContract_StadiumAttributesPeriodOpened_MapsAllScalarFields()
    {
        var periodId  = StadiumAttributesPeriodId.New();
        var from      = new DateOnly(1970, 4, 1);
        var prevClose = new DateOnly(1970, 4, 1);

        var @event = new StadiumAttributesPeriodOpened(
            StadiumId:              SomeStadiumId,
            PeriodId:               periodId,
            EffectiveFrom:          from,
            PreviousPeriodClosedAt: prevClose,
            PlayingSurface:         PlayingSurfaceType.ArtificialTurf,
            RoofType:               RoofType.FixedRoof,
            Capacity:               50000,
            Dimensions:             SomeDims,
            OccurredAt:             Now);

        var contract = (Contract.StadiumAttributesPeriodOpened)_sut.ToContract(@event);

        Assert.Multiple(() =>
        {
            Assert.That(contract.StadiumId,              Is.EqualTo(SomeStadiumId.Value));
            Assert.That(contract.PeriodId,               Is.EqualTo(periodId.Value));
            Assert.That(contract.EffectiveFrom,          Is.EqualTo(from));
            Assert.That(contract.PreviousPeriodClosedAt, Is.EqualTo(prevClose));
            Assert.That((int)contract.PlayingSurface,    Is.EqualTo((int)PlayingSurfaceType.ArtificialTurf));
            Assert.That((int)contract.Type,              Is.EqualTo((int)RoofType.FixedRoof));
            Assert.That(contract.Capacity,               Is.EqualTo(50000));
            Assert.That(contract.OccurredAt,             Is.EqualTo(Now));
        });
    }

    [Test]
    public void ToContract_StadiumAttributesPeriodOpened_MapsDimensions()
    {
        var @event = BuildPeriodOpenedEvent(dims: SomeDims);
        var contract = (Contract.StadiumAttributesPeriodOpened)_sut.ToContract(@event);

        Assert.That(contract.Dimensions, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(contract.Dimensions!.LeftField,  Is.EqualTo(SomeDims.LeftField));
            Assert.That(contract.Dimensions.Center,      Is.EqualTo(SomeDims.Center));
            Assert.That(contract.Dimensions.RightField,  Is.EqualTo(SomeDims.RightField));
        });
    }

    [Test]
    public void ToContract_StadiumAttributesPeriodOpened_NullDimensions_MapsToNull()
    {
        var @event   = BuildPeriodOpenedEvent(dims: null);
        var contract = (Contract.StadiumAttributesPeriodOpened)_sut.ToContract(@event);
        Assert.That(contract.Dimensions, Is.Null);
    }

    [Test]
    public void ToContract_StadiumAttributesPeriodOpened_NullPreviousPeriodClosedAt_MapsToNull()
    {
        var @event   = BuildPeriodOpenedEvent(previousPeriodClosedAt: null);
        var contract = (Contract.StadiumAttributesPeriodOpened)_sut.ToContract(@event);
        Assert.That(contract.PreviousPeriodClosedAt, Is.Null);
    }

    // ── Unknown event type ────────────────────────────────────────────────────

    [Test]
    public void ToContract_UnknownEventType_ThrowsInvalidOperationException()
    {
        var unknownEvent = new UnknownTestEvent(Now);
        Assert.That(() => _sut.ToContract(unknownEvent), Throws.InvalidOperationException);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private StadiumRegistered BuildRegisteredEvent(
        FieldDimensions? dimensions        = null,
        int? capacity                      = 37755,
        IReadOnlyList<StadiumExternalId>? externalIds = null) =>
        new(
            StadiumId:           SomeStadiumId,
            Name:                "Fenway Park",
            Location:            SomeLocation,
            OpenedOn:            new DateOnly(1912, 4, 20),
            RoofType:            RoofType.OpenAir,
            Orientation:         StadiumOrientation.NE,
            PlayingSurface:      PlayingSurfaceType.NaturalGrass,
            Elevation:           19,
            Capacity:            capacity,
            Dimensions:          dimensions ?? SomeDims,
            InitialExternalIds:  externalIds ?? Array.Empty<StadiumExternalId>(),
            OccurredAt:          Now);

    private StadiumAttributesPeriodOpened BuildPeriodOpenedEvent(
        FieldDimensions? dims               = null,
        DateOnly? previousPeriodClosedAt    = null) =>
        new(
            StadiumId:              SomeStadiumId,
            PeriodId:               StadiumAttributesPeriodId.New(),
            EffectiveFrom:          new DateOnly(1970, 4, 1),
            PreviousPeriodClosedAt: previousPeriodClosedAt,
            PlayingSurface:         PlayingSurfaceType.NaturalGrass,
            RoofType:               RoofType.OpenAir,
            Capacity:               37755,
            Dimensions:             dims,
            OccurredAt:             Now);

    private StadiumAttributesUpdated BuildAttributesUpdatedEvent() =>
        new(
            StadiumId:         SomeStadiumId,
            OldName:           "Old Name",
            NewName:           "New Name",
            OldPlayingSurface: PlayingSurfaceType.NaturalGrass,
            NewPlayingSurface: PlayingSurfaceType.NaturalGrass,
            OldCapacity:       37000,
            NewCapacity:       37000,
            OldDimensions:     SomeDims,
            NewDimensions:     SomeDims,
            OccurredAt:        Now);

    /// <summary>Sentinel event type with no mapping — used to test the throw path.</summary>
    private sealed record UnknownTestEvent(DateTimeOffset OccurredAt) : StadiumService.Domain.IDomainEvent;
}
