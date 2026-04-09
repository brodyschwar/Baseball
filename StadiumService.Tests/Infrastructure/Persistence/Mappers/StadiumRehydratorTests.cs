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

    private static StadiumPersistenceModel BuildModel(
        Guid? id = null,
        int? dimLF = 310, int? dimC = 420, int? dimRF = 302,
        int? dimLC = null, int? dimRC = null,
        DateOnly? closedOn = null)
    {
        return new StadiumPersistenceModel
        {
            Id              = id ?? Guid.NewGuid(),
            Name            = "Fenway Park",
            LocationCity    = "Boston",
            LocationState   = "MA",
            LocationCountry = "USA",
            OpenedOn        = new DateOnly(1912, 4, 20),
            ClosedOn        = closedOn,
            Type            = (int)StadiumType.OpenAir,
            Orientation     = (int)StadiumOrientation.NE,
            PlayingSurface  = (int)PlayingSurfaceType.NaturalGrass,
            Elevation       = 19,
            Capacity        = 37755,
            DimensionsLeftField   = dimLF,
            DimensionsCenter      = dimC,
            DimensionsRightField  = dimRF,
            DimensionsLeftCenter  = dimLC,
            DimensionsRightCenter = dimRC,
            ExternalIds = []
        };
    }

    [Test]
    public void Rehydrate_ShouldReconstructCoreAttributes()
    {
        var model = BuildModel();

        var result = _sut.Rehydrate(model);

        Assert.That(result.IsError, Is.False);
        var stadium = result.Value;
        Assert.Multiple(() =>
        {
            Assert.That(stadium.Id.Value,         Is.EqualTo(model.Id));
            Assert.That(stadium.Name,             Is.EqualTo(model.Name));
            Assert.That(stadium.Location.City,    Is.EqualTo(model.LocationCity));
            Assert.That(stadium.Location.State,   Is.EqualTo(model.LocationState));
            Assert.That(stadium.Location.Country, Is.EqualTo(model.LocationCountry));
            Assert.That(stadium.OpenedOn,         Is.EqualTo(model.OpenedOn));
            Assert.That(stadium.ClosedOn,         Is.EqualTo(model.ClosedOn));
            Assert.That(stadium.Type,             Is.EqualTo((StadiumType)model.Type));
            Assert.That(stadium.Orientation,      Is.EqualTo((StadiumOrientation)model.Orientation));
            Assert.That(stadium.PlayingSurface,   Is.EqualTo((PlayingSurfaceType)model.PlayingSurface));
            Assert.That(stadium.Elevation,        Is.EqualTo(model.Elevation));
            Assert.That(stadium.Capacity,         Is.EqualTo(model.Capacity));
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
        var mapper  = new StadiumMapper();
        var model   = BuildModel(dimLC: 379, dimRC: 380);

        var stadium       = _sut.Rehydrate(model).Value;
        var roundTripped  = new StadiumPersistenceModel { ExternalIds = [] };
        mapper.Map(stadium, roundTripped);

        Assert.Multiple(() =>
        {
            Assert.That(roundTripped.Id,              Is.EqualTo(model.Id));
            Assert.That(roundTripped.Name,            Is.EqualTo(model.Name));
            Assert.That(roundTripped.LocationCity,    Is.EqualTo(model.LocationCity));
            Assert.That(roundTripped.LocationState,   Is.EqualTo(model.LocationState));
            Assert.That(roundTripped.LocationCountry, Is.EqualTo(model.LocationCountry));
            Assert.That(roundTripped.Elevation,       Is.EqualTo(model.Elevation));
            Assert.That(roundTripped.Capacity,        Is.EqualTo(model.Capacity));
            Assert.That(roundTripped.DimensionsLeftField,   Is.EqualTo(model.DimensionsLeftField));
            Assert.That(roundTripped.DimensionsCenter,      Is.EqualTo(model.DimensionsCenter));
            Assert.That(roundTripped.DimensionsRightField,  Is.EqualTo(model.DimensionsRightField));
            Assert.That(roundTripped.DimensionsLeftCenter,  Is.EqualTo(model.DimensionsLeftCenter));
            Assert.That(roundTripped.DimensionsRightCenter, Is.EqualTo(model.DimensionsRightCenter));
        });
    }
}
