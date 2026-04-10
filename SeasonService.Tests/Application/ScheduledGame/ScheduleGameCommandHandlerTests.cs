using ErrorOr;
using Microsoft.Extensions.Time.Testing;
using Moq;
using SeasonService.Application.Abstractions.ExternalServices;
using SeasonService.Application.Abstractions.Repositories;
using SeasonService.Application.ScheduledGame.ScheduleGame;
using SeasonService.Domain.Enums;
using SeasonService.Domain.ValueObjects;
using SeasonServiceTests.Builders;
using DomainGame = SeasonService.Domain.ScheduledGame.ScheduledGame;
using DomainSeason = SeasonService.Domain.Season.Season;

namespace SeasonServiceTests.Application.ScheduledGame;

[TestFixture]
public class ScheduleGameCommandHandlerTests
{
    private Mock<ISeasonRepository> _seasonRepo = null!;
    private Mock<IScheduledGameRepository> _gameRepo = null!;
    private Mock<IUnitOfWork> _unitOfWork = null!;
    private Mock<IStadiumServiceClient> _stadiumClient = null!;
    private FakeTimeProvider _clock = null!;
    private ScheduleGameCommandHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _seasonRepo    = new Mock<ISeasonRepository>();
        _gameRepo      = new Mock<IScheduledGameRepository>();
        _unitOfWork    = new Mock<IUnitOfWork>();
        _stadiumClient = new Mock<IStadiumServiceClient>();
        _clock         = new FakeTimeProvider();

        _handler = new ScheduleGameCommandHandler(
            _seasonRepo.Object, _gameRepo.Object, _unitOfWork.Object,
            _stadiumClient.Object, _clock);
    }

    private ScheduleGameCommand DefaultCommand() => new(
        SeasonBuilder.DefaultLeagueId, 2024,
        SeasonBuilder.DefaultHomeTeamId,
        SeasonBuilder.DefaultAwayTeamId,
        ScheduledGameBuilder.DefaultStadiumId,
        ScheduledGameBuilder.DefaultScheduledAt,
        GameType.RegularSeason);

    private void SetupHappyPath(DomainSeason season)
    {
        _seasonRepo.Setup(r => r.GetByIdAsync(It.IsAny<SeasonId>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(season);
        _stadiumClient.Setup(c => c.WasStadiumActiveOnAsync(It.IsAny<StadiumId>(), It.IsAny<DateOnly>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _gameRepo.Setup(r => r.AddAsync(It.IsAny<DomainGame>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success);
        _unitOfWork.Setup(u => u.CommitAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success);
    }

    [Test]
    public async Task HandleAsync_ValidCommand_ReturnsScheduledGameId()
    {
        var season = SeasonBuilder.WithTwoTeams(2024);
        SetupHappyPath(season);

        var result = await _handler.HandleAsync(DefaultCommand());

        Assert.That(result.IsError, Is.False);
        Assert.That(result.Value.Value, Is.Not.EqualTo(Guid.Empty));
        _gameRepo.Verify(r => r.AddAsync(It.IsAny<DomainGame>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task HandleAsync_HomeTeamNotInSeason_ReturnsValidationError()
    {
        var season = SeasonBuilder.Empty(2024); // no teams
        _seasonRepo.Setup(r => r.GetByIdAsync(It.IsAny<SeasonId>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(season);

        var result = await _handler.HandleAsync(DefaultCommand());

        Assert.That(result.IsError, Is.True);
        Assert.That(result.Errors[0].Type, Is.EqualTo(ErrorType.Validation));
    }

    [Test]
    public async Task HandleAsync_AwayTeamNotInSeason_ReturnsValidationError()
    {
        var season = SeasonBuilder.Empty(2024);
        season.AddTeam(SeasonBuilder.DefaultHomeTeamId, SeasonBuilder.DefaultDivisionId,
            SeasonBuilder.DefaultConferenceId); // only home team
        season.ClearDomainEvents();
        _seasonRepo.Setup(r => r.GetByIdAsync(It.IsAny<SeasonId>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(season);

        var result = await _handler.HandleAsync(DefaultCommand());

        Assert.That(result.IsError, Is.True);
        Assert.That(result.Errors[0].Type, Is.EqualTo(ErrorType.Validation));
    }

    [Test]
    public async Task HandleAsync_StadiumNotActive_ReturnsValidationError()
    {
        var season = SeasonBuilder.WithTwoTeams(2024);
        _seasonRepo.Setup(r => r.GetByIdAsync(It.IsAny<SeasonId>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(season);
        _stadiumClient.Setup(c => c.WasStadiumActiveOnAsync(It.IsAny<StadiumId>(), It.IsAny<DateOnly>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var result = await _handler.HandleAsync(DefaultCommand());

        Assert.That(result.IsError, Is.True);
        Assert.That(result.Errors[0].Type, Is.EqualTo(ErrorType.Validation));
    }

    [Test]
    public async Task HandleAsync_HomeEqualsAway_ReturnsDomainError()
    {
        var season = SeasonBuilder.WithTwoTeams(2024);
        SetupHappyPath(season);

        // Command with same team as home and away
        var command = new ScheduleGameCommand(
            SeasonBuilder.DefaultLeagueId, 2024,
            SeasonBuilder.DefaultHomeTeamId,
            SeasonBuilder.DefaultHomeTeamId, // same!
            ScheduledGameBuilder.DefaultStadiumId,
            ScheduledGameBuilder.DefaultScheduledAt,
            GameType.RegularSeason);

        var result = await _handler.HandleAsync(command);

        Assert.That(result.IsError, Is.True);
    }
}
