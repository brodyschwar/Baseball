using NUnit.Framework;
using StadiumService.Domain.Enums;
using StadiumService.Domain.ValueObjects;
using StadiumService.Infrastructure.Persistence.Mappers;
using StadiumService.Infrastructure.Persistence.PersistenceModels;
using StadiumServiceTests.Builders;
using Stadium = StadiumService.Domain.Stadium.Stadium;

namespace StadiumServiceTests.Infrastructure.Persistence.Mappers;

[TestFixture]
public class StadiumMapperTests
{
    private StadiumMapper _sut = null!;

    [SetUp]
    public void SetUp() => _sut = new StadiumMapper();

    [Test]
    public void Map_ShouldMapCoreAttributes()
    {
        var stadium = StadiumBuilder.Fenway();
        var model   = new StadiumPersistenceModel();

        _sut.Map(stadium, model);

        Assert.Multiple(() =>
        {
            Assert.That(model.Id,              Is.EqualTo(stadium.Id.Value));
            Assert.That(model.Name,            Is.EqualTo(stadium.Name));
            Assert.That(model.LocationCity,    Is.EqualTo(stadium.Location.City));
            Assert.That(model.LocationState,   Is.EqualTo(stadium.Location.State));
            Assert.That(model.LocationCountry, Is.EqualTo(stadium.Location.Country));
            Assert.That(model.OpenedOn,        Is.EqualTo(stadium.OpenedOn));
            Assert.That(model.ClosedOn,        Is.EqualTo(stadium.ClosedOn));
            Assert.That(model.Type,            Is.EqualTo((int)stadium.Type));
            Assert.That(model.Orientation,     Is.EqualTo((int)stadium.Orientation));
            Assert.That(model.PlayingSurface,  Is.EqualTo((int)stadium.PlayingSurface));
            Assert.That(model.Elevation,       Is.EqualTo(stadium.Elevation));
            Assert.That(model.Capacity,        Is.EqualTo(stadium.Capacity));
        });
    }

    [Test]
    public void Map_ShouldDecomposeDimensions_WhenPresent()
    {
        var stadium = StadiumBuilder.Fenway();
        var model   = new StadiumPersistenceModel();

        _sut.Map(stadium, model);

        Assert.Multiple(() =>
        {
            Assert.That(model.DimensionsLeftField,   Is.EqualTo(stadium.Dimensions!.LeftField));
            Assert.That(model.DimensionsCenter,      Is.EqualTo(stadium.Dimensions!.Center));
            Assert.That(model.DimensionsRightField,  Is.EqualTo(stadium.Dimensions!.RightField));
            Assert.That(model.DimensionsLeftCenter,  Is.EqualTo(stadium.Dimensions!.LeftCenter));
            Assert.That(model.DimensionsRightCenter, Is.EqualTo(stadium.Dimensions!.RightCenter));
        });
    }

    [Test]
    public void Map_ShouldNullAllDimensionColumns_WhenDimensionsIsNull()
    {
        var stadium = StadiumBuilder.NoDimensions();
        var model   = new StadiumPersistenceModel();

        _sut.Map(stadium, model);

        Assert.Multiple(() =>
        {
            Assert.That(model.DimensionsLeftField,   Is.Null);
            Assert.That(model.DimensionsLeftCenter,  Is.Null);
            Assert.That(model.DimensionsCenter,      Is.Null);
            Assert.That(model.DimensionsRightCenter, Is.Null);
            Assert.That(model.DimensionsRightField,  Is.Null);
        });
    }

    [Test]
    public void Map_ShouldAddNewExternalId()
    {
        var stadium = StadiumBuilder.Fenway();
        stadium.AssignExternalId(new StadiumExternalId(StadiumExternalIdSource.Retrosheet, "BOS07"));
        var model = new StadiumPersistenceModel();

        _sut.Map(stadium, model);

        Assert.That(model.ExternalIds, Has.Count.EqualTo(1));
        Assert.Multiple(() =>
        {
            Assert.That(model.ExternalIds[0].Source, Is.EqualTo((int)StadiumExternalIdSource.Retrosheet));
            Assert.That(model.ExternalIds[0].Value,  Is.EqualTo("BOS07"));
        });
    }

    [Test]
    public void Map_ShouldRemoveExternalId_WhenNoLongerPresentOnAggregate()
    {
        var stadium = StadiumBuilder.Fenway();
        // Stadium has no external IDs; model has a stale one.
        var model = new StadiumPersistenceModel
        {
            ExternalIds =
            [
                new StadiumExternalIdPersistenceModel
                {
                    StadiumId = stadium.Id.Value,
                    Source    = (int)StadiumExternalIdSource.MlbStatsApi,
                    Value     = "3313"
                }
            ]
        };

        _sut.Map(stadium, model);

        Assert.That(model.ExternalIds, Is.Empty);
    }

    [Test]
    public void Map_ShouldPreserveExistingExternalId_WhenSourceUnchanged()
    {
        var stadium = StadiumBuilder.Fenway();
        stadium.AssignExternalId(new StadiumExternalId(StadiumExternalIdSource.MlbStatsApi, "3313"));
        var model = new StadiumPersistenceModel
        {
            ExternalIds =
            [
                new StadiumExternalIdPersistenceModel
                {
                    StadiumId = stadium.Id.Value,
                    Source    = (int)StadiumExternalIdSource.MlbStatsApi,
                    Value     = "3313"
                }
            ]
        };

        _sut.Map(stadium, model);

        Assert.That(model.ExternalIds, Has.Count.EqualTo(1));
        Assert.That(model.ExternalIds[0].Value, Is.EqualTo("3313"));
    }

    [Test]
    public void Map_ShouldSetClosedOn_WhenStadiumIsClosed()
    {
        var stadium = StadiumBuilder.Closed();
        var model   = new StadiumPersistenceModel();

        _sut.Map(stadium, model);

        Assert.That(model.ClosedOn, Is.Not.Null);
        Assert.That(model.ClosedOn, Is.EqualTo(stadium.ClosedOn));
    }

    [Test]
    public void Map_ShouldLeaveClosedOnNull_WhenStadiumIsActive()
    {
        var stadium = StadiumBuilder.Fenway();
        var model   = new StadiumPersistenceModel();

        _sut.Map(stadium, model);

        Assert.That(model.ClosedOn, Is.Null);
    }
}
