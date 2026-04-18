using NUnit.Framework;
using StadiumService.Domain;
using StadiumService.Domain.Enums;
using StadiumService.Infrastructure.Persistence.Mappers;
using StadiumService.Infrastructure.Persistence.PersistenceModels;

namespace StadiumServiceTests.Infrastructure.Persistence.Mappers;

[TestFixture]
public class StadiumRehydratorTests
{
    private StadiumRehydrator _sut = null!;

    [SetUp]
    public void SetUp() => _sut = new StadiumRehydrator();

    private static StadiumAttributesPeriodPersistenceModel BuildPeriod(
        Guid? stadiumId = null,
        int? dimLF = 310, int? dimC = 420, int? dimRF = 302,
        int? dimLC = null, int? dimRC = null) =>
        new()
        {
            Id             = Guid.NewGuid(),
            StadiumId      = stadiumId ?? Guid.NewGuid(),
            PlayingSurface = (int)PlayingSurfaceType.NaturalGrass,
            RoofType       = (int)RoofType.OpenAir,
            Capacity       = 37755,
            DimensionsLeftField   = dimLF,
            DimensionsCenter      = dimC,
            DimensionsRightField  = dimRF,
            DimensionsLeftCenter  = dimLC,
            DimensionsRightCenter = dimRC,
            EffectiveFrom  = new DateOnly(1912, 4, 20),
            EffectiveTo    = null,
        };

    private static StadiumPersistenceModel BuildModel(
        Guid? id = null,
        int? dimLF = 310, int? dimC = 420, int? dimRF = 302,
        int? dimLC = null, int? dimRC = null,
        DateOnly? closedOn = null)
    {
        var sid = id ?? Guid.NewGuid();
        return new StadiumPersistenceModel
        {
            Id              = sid,
            Name            = "Fenway Park",
            LocationCity    = "Boston",
            LocationState   = "MA",
            LocationCountry = "USA",
            OpenedOn        = new DateOnly(1912, 4, 20),
            ClosedOn        = closedOn,
            Orientation     = (int)StadiumOrientation.NE,
            Elevation       = 19,
            ExternalIds     = [],
            AttributePeriods =
            [
                new StadiumAttributesPeriodPersistenceModel
                {
                    Id             = Guid.NewGuid(),
                    StadiumId      = sid,
                    PlayingSurface = (int)PlayingSurfaceType.NaturalGrass,
                    RoofType       = (int)RoofType.OpenAir,
                    Capacity       = 37755,
                    DimensionsLeftField   = dimLF,
                    DimensionsCenter      = dimC,
                    DimensionsRightField  = dimRF,
                    DimensionsLeftCenter  = dimLC,
                    DimensionsRightCenter = dimRC,
                    EffectiveFrom  = new DateOnly(1912, 4, 20),
                    EffectiveTo    = null,
                }
            ]
        };
    }

    [Test]
    public void Rehydrate_ShouldReconstructCoreAttributes()
    {
        var model = BuildModel();

        var result = _sut.Rehydrate(model);

        Assert.That(result.IsError, Is.False);
        var stadium = result.Value;
        var period  = model.AttributePeriods[0];
        Assert.Multiple(() =>
        {
            Assert.That(stadium.Id.Value,         Is.EqualTo(model.Id));
            Assert.That(stadium.Name,             Is.EqualTo(model.Name));
            Assert.That(stadium.Location.City,    Is.EqualTo(model.LocationCity));
            Assert.That(stadium.Location.State,   Is.EqualTo(model.LocationState));
            Assert.That(stadium.Location.Country, Is.EqualTo(model.LocationCountry));
            Assert.That(stadium.OpenedOn,         Is.EqualTo(model.OpenedOn));
            Assert.That(stadium.ClosedOn,         Is.EqualTo(model.ClosedOn));
            Assert.That(stadium.RoofType,         Is.EqualTo((RoofType)period.RoofType));
            Assert.That(stadium.Orientation,      Is.EqualTo((StadiumOrientation)model.Orientation));
            Assert.That(stadium.PlayingSurface,   Is.EqualTo((PlayingSurfaceType)period.PlayingSurface));
            Assert.That(stadium.Elevation,        Is.EqualTo(model.Elevation));
            Assert.That(stadium.Capacity,         Is.EqualTo(period.Capacity));
        });
    }

    [Test]
    public void Rehydrate_ShouldReconstructDimensions_WhenAllRequiredColumnsPresent()
    {
        var model = BuildModel(dimLF: 310, dimC: 420, dimRF: 302, dimLC: 379, dimRC: 380);

        var result = _sut.Rehydrate(model);

        Assert.That(result.IsError, Is.False);
        var dims = result.Value.Dimensions!;
        Assert.Multiple(() =>
        {
            Assert.That(dims.LeftField,   Is.EqualTo(310));
            Assert.That(dims.Center,      Is.EqualTo(420));
            Assert.That(dims.RightField,  Is.EqualTo(302));
            Assert.That(dims.LeftCenter,  Is.EqualTo(379));
            Assert.That(dims.RightCenter, Is.EqualTo(380));
        });
    }

    [Test]
    public void Rehydrate_ShouldReconstructDimensions_WithoutOptionalColumns()
    {
        var model = BuildModel(dimLF: 310, dimC: 420, dimRF: 302, dimLC: null, dimRC: null);

        var result = _sut.Rehydrate(model);

        Assert.That(result.IsError, Is.False);
        var dims = result.Value.Dimensions!;
        Assert.Multiple(() =>
        {
            Assert.That(dims.LeftField,   Is.EqualTo(310));
            Assert.That(dims.Center,      Is.EqualTo(420));
            Assert.That(dims.RightField,  Is.EqualTo(302));
            Assert.That(dims.LeftCenter,  Is.Null);
            Assert.That(dims.RightCenter, Is.Null);
        });
    }

    [Test]
    public void Rehydrate_ShouldSetDimensionsNull_WhenAllDimensionColumnsNull()
    {
        var model = BuildModel(dimLF: null, dimC: null, dimRF: null);

        var result = _sut.Rehydrate(model);

        Assert.That(result.IsError, Is.False);
        Assert.That(result.Value.Dimensions, Is.Null);
    }

    [Test]
    public void Rehydrate_ShouldThrowDomainException_WhenRequiredDimensionColumnsArePartiallyNull()
    {
        // left_field present but center is null — corrupt data
        var model = BuildModel(dimLF: 310, dimC: null, dimRF: 302);

        Assert.Throws<DomainException>(() => _sut.Rehydrate(model));
    }

    [Test]
    public void Rehydrate_ShouldThrowDomainException_WhenOnlyOneDimensionColumnIsSet()
    {
        var model = BuildModel(dimLF: 310, dimC: null, dimRF: null);

        Assert.Throws<DomainException>(() => _sut.Rehydrate(model));
    }

    [Test]
    public void Rehydrate_ShouldReconstructExternalIds()
    {
        var stadiumId = Guid.NewGuid();
        var model = BuildModel(id: stadiumId);
        model.ExternalIds =
        [
            new StadiumExternalIdPersistenceModel
            {
                StadiumId = stadiumId,
                Source    = (int)StadiumExternalIdSource.MlbStatsApi,
                Value     = "3313"
            },
            new StadiumExternalIdPersistenceModel
            {
                StadiumId = stadiumId,
                Source    = (int)StadiumExternalIdSource.Retrosheet,
                Value     = "BOS07"
            }
        ];

        var result = _sut.Rehydrate(model);

        Assert.That(result.IsError, Is.False);
        var externalIds = result.Value.ExternalIds;
        Assert.That(externalIds, Has.Count.EqualTo(2));
        Assert.That(externalIds.Any(e => e.Source == StadiumExternalIdSource.MlbStatsApi && e.Value == "3313"), Is.True);
        Assert.That(externalIds.Any(e => e.Source == StadiumExternalIdSource.Retrosheet && e.Value == "BOS07"), Is.True);
    }

    [Test]
    public void Rehydrate_ShouldReconstructClosedStadium()
    {
        var closedOn = new DateOnly(2000, 10, 22);
        var model = BuildModel(closedOn: closedOn);

        var result = _sut.Rehydrate(model);

        Assert.That(result.IsError, Is.False);
        Assert.That(result.Value.ClosedOn, Is.EqualTo(closedOn));
        Assert.That(result.Value.IsActive, Is.False);
    }

    [Test]
    public void Rehydrate_RoundTrip_WithMapper_PreservesAllFields()
    {
        var mapper = new StadiumMapper();
        var model  = BuildModel(dimLC: 379, dimRC: 380);
        var srcPeriod = model.AttributePeriods[0];

        var stadium  = _sut.Rehydrate(model).Value;
        var rt       = new StadiumPersistenceModel { ExternalIds = [], AttributePeriods = [] };
        mapper.Map(stadium, rt);

        var rtPeriod = rt.AttributePeriods.Single(p => p.EffectiveTo == null);
        Assert.Multiple(() =>
        {
            Assert.That(rt.Id,              Is.EqualTo(model.Id));
            Assert.That(rt.Name,            Is.EqualTo(model.Name));
            Assert.That(rt.LocationCity,    Is.EqualTo(model.LocationCity));
            Assert.That(rt.LocationState,   Is.EqualTo(model.LocationState));
            Assert.That(rt.LocationCountry, Is.EqualTo(model.LocationCountry));
            Assert.That(rt.Elevation,       Is.EqualTo(model.Elevation));
            Assert.That(rtPeriod.Capacity,                Is.EqualTo(srcPeriod.Capacity));
            Assert.That(rtPeriod.DimensionsLeftField,     Is.EqualTo(srcPeriod.DimensionsLeftField));
            Assert.That(rtPeriod.DimensionsCenter,        Is.EqualTo(srcPeriod.DimensionsCenter));
            Assert.That(rtPeriod.DimensionsRightField,    Is.EqualTo(srcPeriod.DimensionsRightField));
            Assert.That(rtPeriod.DimensionsLeftCenter,    Is.EqualTo(srcPeriod.DimensionsLeftCenter));
            Assert.That(rtPeriod.DimensionsRightCenter,   Is.EqualTo(srcPeriod.DimensionsRightCenter));
        });
    }
}
