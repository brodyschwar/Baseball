using ErrorOr;
using Moq;
using SeasonService.Application.Abstractions.Messaging;
using SeasonService.Application.Abstractions.Repositories;
using SeasonService.Application.Queries;
using SeasonService.Application.Season.RemoveTeamFromSeason;
using SeasonService.Domain.ValueObjects;
using SeasonServiceTests.Builders;
using DomainSeason = SeasonService.Domain.Season.Season;

namespace SeasonServiceTests.Application.Season;

[TestFixture]
public class RemoveTeamFromSeasonCommandHandlerTests
{
    private Mock<IRepository<DomainSeason, SeasonId>> _seasonRepo = null!;
    private Mock<IQueryHandler<AnyGamesForTeamInSeasonQuery, bool>> _anyGames = null!;
    private Mock<IUnitOfWork> _unitOfWork = null!;
    private RemoveTeamFromSeasonCommandHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _seasonRepo = new Mock<IRepository<DomainSeason, SeasonId>>();
        _anyGames   = new Mock<IQueryHandler<AnyGamesForTeamInSeasonQuery, bool>>();
        _unitOfWork = new Mock<IUnitOfWork>();

        _handler = new RemoveTeamFromSeasonCommandHandler(
            _seasonRepo.Object, _unitOfWork.Object, _anyGames.Object);
    }

    private RemoveTeamFromSeasonCommand DefaultCommand() =>
        new(SeasonBuilder.DefaultLeagueId, 2024, SeasonBuilder.DefaultHomeTeamId);

    [Test]
    public async Task HandleAsync_TeamWithNoGames_RemovesTeamAndCommits()
    {
        var season = SeasonBuilder.WithTwoTeams(2024);
        _anyGames.Setup(h => h.HandleAsync(It.IsAny<AnyGamesForTeamInSeasonQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ErrorOr<bool>)false);
        _seasonRepo.Setup(r => r.GetByIdAsync(It.IsAny<SeasonId>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(season);
        _unitOfWork.Setup(u => u.CommitAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success);

        var result = await _handler.HandleAsync(DefaultCommand());

        Assert.That(result.IsError, Is.False);
        Assert.That(season.ContainsTeam(SeasonBuilder.DefaultHomeTeamId), Is.False);
    }

    [Test]
    public async Task HandleAsync_TeamHasGames_ReturnsConflictError()
    {
        _anyGames.Setup(h => h.HandleAsync(It.IsAny<AnyGamesForTeamInSeasonQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ErrorOr<bool>)true);

        var result = await _handler.HandleAsync(DefaultCommand());

        Assert.That(result.IsError, Is.True);
        Assert.That(result.Errors[0].Type, Is.EqualTo(ErrorType.Conflict));
        _seasonRepo.Verify(r => r.GetByIdAsync(It.IsAny<SeasonId>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task HandleAsync_TeamNotInSeason_ReturnsNotFoundError()
    {
        var season = SeasonBuilder.Empty(2024); // team not added
        _anyGames.Setup(h => h.HandleAsync(It.IsAny<AnyGamesForTeamInSeasonQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ErrorOr<bool>)false);
        _seasonRepo.Setup(r => r.GetByIdAsync(It.IsAny<SeasonId>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(season);

        var result = await _handler.HandleAsync(DefaultCommand());

        Assert.That(result.IsError, Is.True);
    }
}
