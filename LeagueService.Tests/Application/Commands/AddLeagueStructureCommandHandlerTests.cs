using ErrorOr;
using LeagueService.Application.Abstractions.Repositories;
using LeagueService.Application.Commands.League.AddLeagueStructure;
using LeagueService.Domain.ValueObjects;
using LeagueServiceTests.Builders;
using Microsoft.Extensions.Time.Testing;
using Moq;
using DomainLeague = LeagueService.Domain.League.League;

namespace LeagueServiceTests.Application.Commands;

[TestFixture]
public class AddLeagueStructureCommandHandlerTests
{
    private static readonly FakeTimeProvider FakeTime =
        new(new DateTimeOffset(2026, 4, 8, 0, 0, 0, TimeSpan.Zero));

    private Mock<IRepository<DomainLeague, LeagueId>> _repositoryMock = null!;
    private Mock<IUnitOfWork> _unitOfWorkMock = null!;
    private AddLeagueStructureCommandHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _repositoryMock = new Mock<IRepository<DomainLeague, LeagueId>>();
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _handler = new AddLeagueStructureCommandHandler(
            _repositoryMock.Object,
            _unitOfWorkMock.Object,
            FakeTime);
    }

    [Test]
    public async Task TestHandleAsync_WhenValid_AddsStructureAndReturnsId()
    {
        var league = LeagueBuilder.Mlb();
        var leagueId = league.Id;

        _repositoryMock
            .Setup(r => r.GetByIdAsync(leagueId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(league);
        _unitOfWorkMock
            .Setup(u => u.CommitAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success);

        var command = new AddLeagueStructureCommand(leagueId, new DateOnly(1969, 1, 1));
        var result = await _handler.HandleAsync(command);

        Assert.That(result.IsError, Is.False);
        Assert.That(result.Value, Is.Not.EqualTo(default(LeagueStructureId)));
        _unitOfWorkMock.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task TestHandleAsync_WhenLeagueNotFound_ReturnsNotFoundError()
    {
        var leagueId = LeagueId.New();

        _repositoryMock
            .Setup(r => r.GetByIdAsync(leagueId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Error.NotFound("League.NotFound", "Not found"));

        var command = new AddLeagueStructureCommand(leagueId, new DateOnly(1969, 1, 1));
        var result = await _handler.HandleAsync(command);

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Type, Is.EqualTo(ErrorType.NotFound));
        _unitOfWorkMock.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task TestHandleAsync_WhenOpenStructureAlreadyExists_ReturnsConflictError()
    {
        var (league, _) = LeagueBuilder.MlbWithStructure(); // already has an open structure
        var leagueId = league.Id;

        _repositoryMock
            .Setup(r => r.GetByIdAsync(leagueId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(league);

        var command = new AddLeagueStructureCommand(leagueId, new DateOnly(2026, 1, 1));
        var result = await _handler.HandleAsync(command);

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Type, Is.EqualTo(ErrorType.Conflict));
        Assert.That(result.FirstError.Code, Is.EqualTo("League.OpenStructureAlreadyExists"));
        _unitOfWorkMock.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
