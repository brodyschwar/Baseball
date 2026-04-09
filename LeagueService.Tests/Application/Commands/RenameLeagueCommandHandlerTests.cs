using ErrorOr;
using LeagueService.Application.Abstractions.Repositories;
using LeagueService.Application.Commands.League.RenameLeague;
using LeagueService.Domain.ValueObjects;
using LeagueServiceTests.Builders;
using Microsoft.Extensions.Time.Testing;
using Moq;
using DomainLeague = LeagueService.Domain.League.League;

namespace LeagueServiceTests.Application.Commands;

[TestFixture]
public class RenameLeagueCommandHandlerTests
{
    private static readonly FakeTimeProvider FakeTime =
        new(new DateTimeOffset(2026, 4, 8, 0, 0, 0, TimeSpan.Zero));

    private Mock<IRepository<DomainLeague, LeagueId>> _repositoryMock = null!;
    private Mock<IUnitOfWork> _unitOfWorkMock = null!;
    private RenameLeagueCommandHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _repositoryMock = new Mock<IRepository<DomainLeague, LeagueId>>();
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _handler = new RenameLeagueCommandHandler(
            _repositoryMock.Object,
            _unitOfWorkMock.Object,
            FakeTime);
    }

    [Test]
    public async Task TestHandleAsync_WhenValid_RenamesLeagueAndCommits()
    {
        var league = LeagueBuilder.Mlb();

        _repositoryMock
            .Setup(r => r.GetByIdAsync(league.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(league);
        _unitOfWorkMock
            .Setup(u => u.CommitAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success);

        var command = new RenameLeagueCommand(league.Id, "MLB Renamed");
        var result = await _handler.HandleAsync(command);

        Assert.That(result.IsError, Is.False);
        Assert.That(league.Name, Is.EqualTo("MLB Renamed"));
        _unitOfWorkMock.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task TestHandleAsync_WhenLeagueNotFound_ReturnsNotFoundError()
    {
        var leagueId = LeagueId.New();

        _repositoryMock
            .Setup(r => r.GetByIdAsync(leagueId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Error.NotFound("League.NotFound", "Not found"));

        var command = new RenameLeagueCommand(leagueId, "New Name");
        var result = await _handler.HandleAsync(command);

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Type, Is.EqualTo(ErrorType.NotFound));
        _unitOfWorkMock.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task TestHandleAsync_WhenNewNameIsEmpty_ReturnsValidationError()
    {
        var league = LeagueBuilder.Mlb();

        _repositoryMock
            .Setup(r => r.GetByIdAsync(league.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(league);

        var command = new RenameLeagueCommand(league.Id, "");
        var result = await _handler.HandleAsync(command);

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Type, Is.EqualTo(ErrorType.Validation));
        _unitOfWorkMock.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
