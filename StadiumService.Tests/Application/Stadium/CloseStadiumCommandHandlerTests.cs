using ErrorOr;
using Microsoft.Extensions.Time.Testing;
using Moq;
using StadiumService.Application.Abstractions.Repositories;
using StadiumService.Application.Commands.Stadium.CloseStadium;
using StadiumService.Application.Stadium;
using StadiumService.Domain.ValueObjects;
using StadiumServiceTests.Builders;
using DomainStadium = StadiumService.Domain.Stadium.Stadium;

namespace StadiumServiceTests.Application.Stadium;

[TestFixture]
public class CloseStadiumCommandHandlerTests
{
    private Mock<IRepository<DomainStadium, StadiumId>> _repo = null!;
    private Mock<IUnitOfWork> _uow = null!;
    private FakeTimeProvider _timeProvider = null!;
    private CloseStadiumCommandHandler _sut = null!;

    [SetUp]
    public void SetUp()
    {
        _repo         = new Mock<IRepository<DomainStadium, StadiumId>>();
        _uow          = new Mock<IUnitOfWork>();
        _timeProvider = new FakeTimeProvider();

        _uow.Setup(u => u.CommitAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success);

        _sut = new CloseStadiumCommandHandler(_repo.Object, _uow.Object, _timeProvider);
    }

    [Test]
    public async Task HandleAsync_ShouldReturnNotFound_WhenStadiumDoesNotExist()
    {
        var id = StadiumId.New();
        _repo.Setup(r => r.GetByIdAsync(id, It.IsAny<CancellationToken>()))
             .ReturnsAsync(StadiumErrors.NotFound(id));

        var result = await _sut.HandleAsync(new CloseStadiumCommand(id, new DateOnly(2020, 1, 1)));

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Type, Is.EqualTo(ErrorType.NotFound));
    }

    [Test]
    public async Task HandleAsync_ShouldCloseStadium_WhenCommandIsValid()
    {
        var stadium  = StadiumBuilder.Fenway();
        var closedOn = new DateOnly(2024, 9, 30);
        _repo.Setup(r => r.GetByIdAsync(stadium.Id, It.IsAny<CancellationToken>()))
             .ReturnsAsync(stadium);

        var result = await _sut.HandleAsync(new CloseStadiumCommand(stadium.Id, closedOn));

        Assert.That(result.IsError, Is.False);
        Assert.That(stadium.ClosedOn, Is.EqualTo(closedOn));
        Assert.That(stadium.IsActive, Is.False);
        _uow.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task HandleAsync_ShouldReturnError_WhenStadiumAlreadyClosed()
    {
        var stadium = StadiumBuilder.Closed();
        _repo.Setup(r => r.GetByIdAsync(stadium.Id, It.IsAny<CancellationToken>()))
             .ReturnsAsync(stadium);

        var result = await _sut.HandleAsync(new CloseStadiumCommand(stadium.Id, new DateOnly(2025, 1, 1)));

        Assert.That(result.IsError, Is.True);
        _uow.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task HandleAsync_ShouldReturnError_WhenClosedOnIsBeforeOpenedOn()
    {
        var stadium = StadiumBuilder.Fenway(); // opened 1912-04-20
        _repo.Setup(r => r.GetByIdAsync(stadium.Id, It.IsAny<CancellationToken>()))
             .ReturnsAsync(stadium);

        var result = await _sut.HandleAsync(new CloseStadiumCommand(stadium.Id, new DateOnly(1900, 1, 1)));

        Assert.That(result.IsError, Is.True);
        _uow.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
