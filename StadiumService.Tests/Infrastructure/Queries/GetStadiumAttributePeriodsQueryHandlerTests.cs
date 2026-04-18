using MockQueryable;
using MockQueryable.Moq;
using Moq;
using StadiumService.Application.Queries.Stadium.GetStadiumAttributePeriods;
using StadiumService.Domain.Enums;
using StadiumService.Domain.ValueObjects;
using StadiumService.Infrastructure.Abstractions;
using StadiumService.Infrastructure.Persistence.PersistenceModels;
using StadiumService.Infrastructure.Queries.Stadium.GetStadiumAttributePeriods;

namespace StadiumServiceTests.Infrastructure.Queries;

[TestFixture]
public class GetStadiumAttributePeriodsQueryHandlerTests
{
    private Mock<IStadiumDbQueryContext>       _db  = null!;
    private GetStadiumAttributePeriodsQueryHandler _sut = null!;

    [SetUp]
    public void SetUp()
    {
        _db  = new Mock<IStadiumDbQueryContext>();
        _sut = new GetStadiumAttributePeriodsQueryHandler(_db.Object);
    }

    private static StadiumPersistenceModel StadiumRow(Guid id) =>
        new() { Id = id, Name = "Fenway Park", OpenedOn = new DateOnly(1912, 4, 20) };

    private static StadiumAttributesPeriodPersistenceModel PeriodRow(
        Guid stadiumId,
        DateOnly effectiveFrom,
        DateOnly? effectiveTo = null,
        int? dimLF = null) =>
        new()
        {
            Id             = Guid.NewGuid(),
            StadiumId      = stadiumId,
            PlayingSurface = (int)PlayingSurfaceType.NaturalGrass,
            RoofType       = (int)RoofType.OpenAir,
            Capacity       = 37755,
            DimensionsLeftField  = dimLF,
            DimensionsCenter     = dimLF.HasValue ? 420 : null,
            DimensionsRightField = dimLF.HasValue ? 302 : null,
            EffectiveFrom  = effectiveFrom,
            EffectiveTo    = effectiveTo,
        };

    private void SetupStadiums(params StadiumPersistenceModel[] rows)
    {
        _db.Setup(d => d.Stadiums)
           .Returns(rows.AsQueryable().BuildMock());
    }

    private void SetupPeriods(params StadiumAttributesPeriodPersistenceModel[] rows)
    {
        _db.Setup(d => d.AttributePeriods)
           .Returns(rows.AsQueryable().BuildMock());
    }

    // ── Not found ─────────────────────────────────────────────────────────────

    [Test]
    public async Task HandleAsync_ShouldReturnNotFound_WhenStadiumDoesNotExist()
    {
        SetupStadiums();
        SetupPeriods();

        var query  = new GetStadiumAttributePeriodsQuery(StadiumId.New());
        var result = await _sut.HandleAsync(query);

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Type, Is.EqualTo(ErrorOr.ErrorType.NotFound));
    }

    // ── Single open period ────────────────────────────────────────────────────

    [Test]
    public async Task HandleAsync_ShouldReturnOnePeriod_WhenStadiumHasNoHistoricalChanges()
    {
        var id = Guid.NewGuid();
        SetupStadiums(StadiumRow(id));
        SetupPeriods(PeriodRow(id, new DateOnly(1912, 4, 20)));

        var query  = new GetStadiumAttributePeriodsQuery(StadiumId.FromGuid(id));
        var result = await _sut.HandleAsync(query);

        Assert.That(result.IsError, Is.False);
        Assert.That(result.Value, Has.Count.EqualTo(1));

        var period = result.Value[0];
        Assert.That(period.EffectiveFrom, Is.EqualTo(new DateOnly(1912, 4, 20)));
        Assert.That(period.EffectiveTo,   Is.Null);
    }

    // ── Multiple periods ordered by EffectiveFrom ─────────────────────────────

    [Test]
    public async Task HandleAsync_ShouldReturnPeriodsOrderedByEffectiveFrom()
    {
        var id = Guid.NewGuid();
        SetupStadiums(StadiumRow(id));

        // Intentionally supply in reverse order to verify the handler sorts them.
        SetupPeriods(
            PeriodRow(id, new DateOnly(1970, 4, 1), effectiveTo: null),
            PeriodRow(id, new DateOnly(1912, 4, 20), effectiveTo: new DateOnly(1970, 4, 1)));

        var query  = new GetStadiumAttributePeriodsQuery(StadiumId.FromGuid(id));
        var result = await _sut.HandleAsync(query);

        Assert.That(result.IsError, Is.False);
        Assert.That(result.Value, Has.Count.EqualTo(2));
        Assert.That(result.Value[0].EffectiveFrom, Is.EqualTo(new DateOnly(1912, 4, 20)));
        Assert.That(result.Value[1].EffectiveFrom, Is.EqualTo(new DateOnly(1970, 4, 1)));
    }

    [Test]
    public async Task HandleAsync_ShouldMapClosedAndOpenPeriods_Correctly()
    {
        var id = Guid.NewGuid();
        SetupStadiums(StadiumRow(id));
        SetupPeriods(
            PeriodRow(id, new DateOnly(1912, 4, 20), effectiveTo: new DateOnly(1970, 4, 1)),
            PeriodRow(id, new DateOnly(1970, 4, 1),  effectiveTo: null));

        var query  = new GetStadiumAttributePeriodsQuery(StadiumId.FromGuid(id));
        var result = await _sut.HandleAsync(query);

        Assert.That(result.IsError, Is.False);
        var closed = result.Value.Single(p => p.EffectiveTo is not null);
        var open   = result.Value.Single(p => p.EffectiveTo is null);

        Assert.That(closed.EffectiveTo, Is.EqualTo(new DateOnly(1970, 4, 1)));
        Assert.That(open.EffectiveTo,   Is.Null);
    }

    // ── Attribute mapping ─────────────────────────────────────────────────────

    [Test]
    public async Task HandleAsync_ShouldMapPhysicalAttributes_Correctly()
    {
        var id = Guid.NewGuid();
        SetupStadiums(StadiumRow(id));
        SetupPeriods(new StadiumAttributesPeriodPersistenceModel
        {
            Id             = Guid.NewGuid(),
            StadiumId      = id,
            PlayingSurface = (int)PlayingSurfaceType.ArtificialTurf,
            RoofType       = (int)RoofType.RetractableRoof,
            Capacity       = 45000,
            DimensionsLeftField  = 330,
            DimensionsCenter     = 405,
            DimensionsRightField = 330,
            DimensionsLeftCenter = 375,
            DimensionsRightCenter = 375,
            EffectiveFrom  = new DateOnly(1912, 4, 20),
            EffectiveTo    = null,
        });

        var query  = new GetStadiumAttributePeriodsQuery(StadiumId.FromGuid(id));
        var result = await _sut.HandleAsync(query);

        Assert.That(result.IsError, Is.False);
        var period = result.Value[0];
        Assert.Multiple(() =>
        {
            Assert.That(period.PlayingSurface, Is.EqualTo(PlayingSurfaceType.ArtificialTurf));
            Assert.That(period.RoofType,       Is.EqualTo(RoofType.RetractableRoof));
            Assert.That(period.Capacity,       Is.EqualTo(45000));
            Assert.That(period.Dimensions,     Is.Not.Null);
            Assert.That(period.Dimensions!.LeftField,    Is.EqualTo(330));
            Assert.That(period.Dimensions.Center,        Is.EqualTo(405));
            Assert.That(period.Dimensions.RightField,    Is.EqualTo(330));
            Assert.That(period.Dimensions.LeftCenter,    Is.EqualTo(375));
            Assert.That(period.Dimensions.RightCenter,   Is.EqualTo(375));
        });
    }

    [Test]
    public async Task HandleAsync_ShouldSetDimensionsNull_WhenColumnsAreNull()
    {
        var id = Guid.NewGuid();
        SetupStadiums(StadiumRow(id));
        SetupPeriods(PeriodRow(id, new DateOnly(1912, 4, 20)));

        var query  = new GetStadiumAttributePeriodsQuery(StadiumId.FromGuid(id));
        var result = await _sut.HandleAsync(query);

        Assert.That(result.IsError, Is.False);
        Assert.That(result.Value[0].Dimensions, Is.Null);
    }

    // ── Only returns periods for the requested stadium ─────────────────────────

    [Test]
    public async Task HandleAsync_ShouldOnlyReturnPeriodsForRequestedStadium()
    {
        var targetId = Guid.NewGuid();
        var otherId  = Guid.NewGuid();
        SetupStadiums(StadiumRow(targetId));
        SetupPeriods(
            PeriodRow(targetId, new DateOnly(1912, 4, 20)),
            PeriodRow(otherId,  new DateOnly(1995, 4, 26)));

        var query  = new GetStadiumAttributePeriodsQuery(StadiumId.FromGuid(targetId));
        var result = await _sut.HandleAsync(query);

        Assert.That(result.IsError, Is.False);
        Assert.That(result.Value, Has.Count.EqualTo(1));
        Assert.That(result.Value[0].EffectiveFrom, Is.EqualTo(new DateOnly(1912, 4, 20)));
    }
}
