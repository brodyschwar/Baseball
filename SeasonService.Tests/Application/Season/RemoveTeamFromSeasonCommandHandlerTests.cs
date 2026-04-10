using ErrorOr;
using Moq;
using SeasonService.Application.Abstractions.Repositories;
using SeasonService.Application.Season.RemoveTeamFromSeason;
using SeasonService.Domain.ValueObjects;
using SeasonServiceTests.Builders;
using DomainSeason = SeasonService.Domain.Season.Season;

namespace SeasonServiceTests.Application.Season;

[TestFixture]
public class RemoveTeamFromSeasonCommandHandlerTests
{
    private Mock<ISeasonRepository> _seasonRepo = null!;
    private Mock<IScheduledGameRepository> _gameRepo = null!;
    private Mock<IUnitOfWork> _unitOfWork = null!;
    private RemoveTeamFromSeasonCommandHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _seasonRepo = new Mock<ISeasonRepository>();
        _gameRepo   = new Mock<IScheduledGameRepository>();
        _unitOfWork = new Mock<IUnitOfWork>();

        _handler = new RemoveTeamFromSeasonCommandHandler(
            _seasonRepo.Object, _gameRepo.Object, _unitOfWork.Object);
    }

    private RemoveTeamFromSeasonCommand DefaultCommand() =>
        new(SeasonBuilder.DefaultLeagueId, 2024, SeasonBuilder.DefaultHomeTeamId);

    [Test]
    public async Task HandleAsync_TeamWithNoGames_RemovesTeamAndCommits()
    {
        var season = SeasonBuilder.WithTwoTeams(2024);
        _gameRepo.Setup(r => r.AnyGamesForTeamInSeasonAsync(It.IsAny<TeamId>(), It.IsAny<SeasonId>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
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
        _gameRepo.Setup(r => r.AnyGamesForTeamInSeasonAsync(It.IsAny<TeamId>(), It.IsAny<SeasonId>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var result = await _handler.HandleAsync(DefaultCommand());

        Assert.That(result.IsError, Is.True);
        Assert.That(result.Errors[0].Type, Is.EqualTo(ErrorType.Conflict));
        _seasonRepo.Verify(r => r.GetByIdAsync(It.IsAny<SeasonId>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task HandleAsync_TeamNotInSeason_ReturnsNotFoundError()
    {
        var season = SeasonBuilder.Empty(2024); // team not added
        _gameRepo.Setup(r => r.AnyGamesForTeamInSeasonAsync(It.IsAny<TeamId>(), It.IsAny<SeasonId>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _seasonRepo.Setup(r => r.GetByIdAsync(It.IsAny<SeasonId>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(season);

        var result = await _handler.HandleAsync(DefaultCommand());

        Assert.That(result.IsError, Is.True);
    }
}
