using ErrorOr;
using LeagueService.Application.Abstractions.Repositories;
using LeagueService.Application.Commands.League.AssignLeagueExternalId;
using LeagueService.Domain.Enums;
using LeagueService.Domain.ValueObjects;
using LeagueServiceTests.Builders;
using Microsoft.Extensions.Time.Testing;
using Moq;
using DomainLeague = LeagueService.Domain.League.League;

namespace LeagueServiceTests.Application.Commands;

[TestFixture]
public class AssignLeagueExternalIdCommandHandlerTests
{
    private static readonly FakeTimeProvider FakeTime =
        new(new DateTimeOffset(2026, 4, 8, 0, 0, 0, TimeSpan.Zero));

    private Mock<IRepository<DomainLeague, LeagueId>> _repositoryMock = null!;
    private Mock<IUnitOfWork> _unitOfWorkMock = null!;
    private AssignLeagueExternalIdCommandHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _repositoryMock = new Mock<IRepository<DomainLeague, LeagueId>>();
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _handler = new AssignLeagueExternalIdCommandHandler(
            _repositoryMock.Object,
            _unitOfWorkMock.Object,
            FakeTime);
    }

    [Test]
    public async Task TestHandleAsync_WhenValid_AssignsExternalIdAndCommits()
    {
        var league = LeagueBuilder.Mlb();

        _repositoryMock
            .Setup(r => r.GetByIdAsync(league.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(league);
        _unitOfWorkMock
            .Setup(u => u.CommitAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success);

        var command = new AssignLeagueExternalIdCommand(
            league.Id, LeagueExternalIdSource.MlbStatsApi, "1");
        var result = await _handler.HandleAsync(command);

        Assert.That(result.IsError, Is.False);
        _unitOfWorkMock.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task TestHandleAsync_WhenLeagueNotFound_ReturnsNotFoundError()
    {
        var leagueId = LeagueId.New();

        _repositoryMock
            .Setup(r => r.GetByIdAsync(leagueId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Error.NotFound("League.NotFound", "Not found"));

        var command = new AssignLeagueExternalIdCommand(
            leagueId, LeagueExternalIdSource.MlbStatsApi, "1");
        var result = await _handler.HandleAsync(command);

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Type, Is.EqualTo(ErrorType.NotFound));
        _unitOfWorkMock.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task TestHandleAsync_WhenSameSourceAlreadyAssigned_ReturnsConflictError()
    {
        var league = LeagueBuilder.Mlb();
        league.AssignExternalId(LeagueExternalIdSource.MlbStatsApi, "1", FakeTime);
        league.ClearDomainEvents();

        _repositoryMock
            .Setup(r => r.GetByIdAsync(league.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(league);

        // Assigning a different value for the same source should conflict
        var command = new AssignLeagueExternalIdCommand(
            league.Id, LeagueExternalIdSource.MlbStatsApi, "2");
        var result = await _handler.HandleAsync(command);

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Type, Is.EqualTo(ErrorType.Conflict));
        _unitOfWorkMock.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task TestHandleAsync_WhenIdempotentReassign_ReturnsSuccess()
    {
        // Re-assigning the exact same (source, value) is idempotent — no event, no commit needed
        var league = LeagueBuilder.Mlb();
        league.AssignExternalId(LeagueExternalIdSource.MlbStatsApi, "1", FakeTime);
        league.ClearDomainEvents();

        _repositoryMock
            .Setup(r => r.GetByIdAsync(league.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(league);
        _unitOfWorkMock
            .Setup(u => u.CommitAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success);

        var command = new AssignLeagueExternalIdCommand(
            league.Id, LeagueExternalIdSource.MlbStatsApi, "1");
        var result = await _handler.HandleAsync(command);

        Assert.That(result.IsError, Is.False);
    }

    [Test]
    public async Task TestHandleAsync_WhenCommitReturnsUniqueViolation_ReturnsExternalIdConflict()
    {
        var league = LeagueBuilder.Mlb();

        _repositoryMock
            .Setup(r => r.GetByIdAsync(league.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(league);
        _unitOfWorkMock
            .Setup(u => u.CommitAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Error.Conflict(IUnitOfWork.UniqueViolationCode, "ix_league_external_ids_source_value"));

        var command = new AssignLeagueExternalIdCommand(
            league.Id, LeagueExternalIdSource.Retrosheet, "MLB");
        var result = await _handler.HandleAsync(command);

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Type, Is.EqualTo(ErrorType.Conflict));
        Assert.That(result.FirstError.Code, Is.EqualTo("League.ExternalIdConflict"));
    }
}
