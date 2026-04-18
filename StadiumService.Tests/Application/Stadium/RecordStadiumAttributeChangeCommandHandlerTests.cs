using ErrorOr;
using Microsoft.Extensions.Time.Testing;
using Moq;
using StadiumService.Application.Abstractions.Repositories;
using StadiumService.Application.Commands.Stadium.RecordStadiumAttributeChange;
using StadiumService.Application.Stadium;
using StadiumService.Domain.Enums;
using StadiumService.Domain.ValueObjects;
using StadiumServiceTests.Builders;
using DomainStadium = StadiumService.Domain.Stadium.Stadium;

namespace StadiumServiceTests.Application.Stadium;

[TestFixture]
public class RecordStadiumAttributeChangeCommandHandlerTests
{
    private Mock<IRepository<DomainStadium, StadiumId>> _repo = null!;
    private Mock<IUnitOfWork>                           _uow  = null!;
    private FakeTimeProvider                            _timeProvider = null!;
    private RecordStadiumAttributeChangeCommandHandler  _sut  = null!;

    [SetUp]
    public void SetUp()
    {
        _repo         = new Mock<IRepository<DomainStadium, StadiumId>>();
        _uow          = new Mock<IUnitOfWork>();
        _timeProvider = new FakeTimeProvider();

        _uow.Setup(u => u.CommitAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success);

        _sut = new RecordStadiumAttributeChangeCommandHandler(_repo.Object, _uow.Object, _timeProvider);
    }

    private RecordStadiumAttributeChangeCommand ValidCommand(StadiumId id, DateOnly? effectiveFrom = null) =>
        new(id,
            EffectiveFrom:  effectiveFrom ?? new DateOnly(1950, 4, 1),
            PlayingSurface: PlayingSurfaceType.ArtificialTurf,
            RoofType:       RoofType.OpenAir,
            Capacity:       null,
            Dimensions:     null);

    [Test]
    public async Task HandleAsync_ShouldReturnNotFound_WhenStadiumDoesNotExist()
    {
        var id = StadiumId.New();
        _repo.Setup(r => r.GetByIdAsync(id, It.IsAny<CancellationToken>()))
             .ReturnsAsync(StadiumErrors.NotFound(id));

        var result = await _sut.HandleAsync(ValidCommand(id));

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Type, Is.EqualTo(ErrorType.NotFound));
        _uow.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task HandleAsync_ShouldOpenNewAttributePeriod_WhenCommandIsValid()
    {
        var stadium = StadiumBuilder.Fenway(); // opened 1912-04-20
        _repo.Setup(r => r.GetByIdAsync(stadium.Id, It.IsAny<CancellationToken>()))
             .ReturnsAsync(stadium);

        var effectiveFrom = new DateOnly(1970, 4, 1);
        var command = new RecordStadiumAttributeChangeCommand(
            stadium.Id,
            EffectiveFrom:  effectiveFrom,
            PlayingSurface: PlayingSurfaceType.ArtificialTurf,
            RoofType:       RoofType.FixedRoof,
            Capacity:       40000,
            Dimensions:     null);

        var result = await _sut.HandleAsync(command);

        Assert.That(result.IsError, Is.False);
        Assert.That(stadium.AttributePeriods, Has.Count.EqualTo(2));

        var openPeriod = stadium.AttributePeriods.Single(p => p.IsOpen);
        Assert.Multiple(() =>
        {
            Assert.That(openPeriod.EffectiveFrom,  Is.EqualTo(effectiveFrom));
            Assert.That(openPeriod.PlayingSurface, Is.EqualTo(PlayingSurfaceType.ArtificialTurf));
            Assert.That(openPeriod.RoofType,       Is.EqualTo(RoofType.FixedRoof));
            Assert.That(openPeriod.Capacity,       Is.EqualTo(40000));
        });

        _uow.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task HandleAsync_ShouldCloseCurrentPeriod_AtEffectiveFrom()
    {
        var stadium = StadiumBuilder.Fenway(); // opened 1912-04-20
        _repo.Setup(r => r.GetByIdAsync(stadium.Id, It.IsAny<CancellationToken>()))
             .ReturnsAsync(stadium);

        var effectiveFrom = new DateOnly(1970, 4, 1);
        var result = await _sut.HandleAsync(ValidCommand(stadium.Id, effectiveFrom));

        Assert.That(result.IsError, Is.False);
        var closedPeriod = stadium.AttributePeriods.Single(p => !p.IsOpen);
        Assert.That(closedPeriod.EffectiveTo, Is.EqualTo(effectiveFrom));
    }

    [Test]
    public async Task HandleAsync_ShouldReturnError_WhenEffectiveDateTooEarly()
    {
        var stadium = StadiumBuilder.Fenway(); // opening period effective from 1912-04-20
        _repo.Setup(r => r.GetByIdAsync(stadium.Id, It.IsAny<CancellationToken>()))
             .ReturnsAsync(stadium);

        // Same as the open period's EffectiveFrom — not strictly after.
        var command = ValidCommand(stadium.Id, effectiveFrom: new DateOnly(1912, 4, 20));
        var result  = await _sut.HandleAsync(command);

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Type, Is.EqualTo(ErrorType.Validation));
        _uow.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task HandleAsync_ShouldReturnError_WhenCapacityIsNotPositive()
    {
        var stadium = StadiumBuilder.Fenway();
        _repo.Setup(r => r.GetByIdAsync(stadium.Id, It.IsAny<CancellationToken>()))
             .ReturnsAsync(stadium);

        var command = new RecordStadiumAttributeChangeCommand(
            stadium.Id,
            EffectiveFrom:  new DateOnly(1970, 4, 1),
            PlayingSurface: PlayingSurfaceType.NaturalGrass,
            RoofType:       RoofType.OpenAir,
            Capacity:       0,
            Dimensions:     null);

        var result = await _sut.HandleAsync(command);

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Type, Is.EqualTo(ErrorType.Validation));
        _uow.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task HandleAsync_ShouldRaiseDomainEvent_WhenPeriodOpened()
    {
        var stadium = StadiumBuilder.Fenway();
        _repo.Setup(r => r.GetByIdAsync(stadium.Id, It.IsAny<CancellationToken>()))
             .ReturnsAsync(stadium);

        var result = await _sut.HandleAsync(ValidCommand(stadium.Id));

        Assert.That(result.IsError, Is.False);
        Assert.That(stadium.DomainEvents.Any(e =>
            e is StadiumService.Domain.Events.StadiumAttributesPeriodOpened), Is.True);
    }
}
