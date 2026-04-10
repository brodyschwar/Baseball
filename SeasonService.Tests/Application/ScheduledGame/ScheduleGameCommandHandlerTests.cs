using ErrorOr;
using Microsoft.Extensions.Time.Testing;
using Moq;
using SeasonService.Application.Abstractions.Messaging;
using SeasonService.Application.Abstractions.Repositories;
using SeasonService.Application.Queries;
using SeasonService.Application.ScheduledGame.ScheduleGame;
using SeasonService.Domain.Enums;
using SeasonService.Domain.ValueObjects;
using SeasonServiceTests.Builders;
using DomainGame = SeasonService.Domain.ScheduledGame.ScheduledGame;

namespace SeasonServiceTests.Application.ScheduledGame;

[TestFixture]
public class ScheduleGameCommandHandlerTests
{
    private Mock<IRepository<DomainGame, ScheduledGameId>> _gameRepo = null!;
    private Mock<IUnitOfWork> _unitOfWork = null!;
    private Mock<IQueryHandler<DoesSeasonContainTeamQuery, bool>> _containsTeam = null!;
    private Mock<IQueryHandler<WasStadiumActiveOnQuery, bool>> _stadiumActiveOn = null!;
    private FakeTimeProvider _clock = null!;
    private ScheduleGameCommandHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _gameRepo       = new Mock<IRepository<DomainGame, ScheduledGameId>>();
        _unitOfWork     = new Mock<IUnitOfWork>();
        _containsTeam   = new Mock<IQueryHandler<DoesSeasonContainTeamQuery, bool>>();
        _stadiumActiveOn = new Mock<IQueryHandler<WasStadiumActiveOnQuery, bool>>();
        _clock          = new FakeTimeProvider();

        _handler = new ScheduleGameCommandHandler(
            _gameRepo.Object, _unitOfWork.Object,
            _containsTeam.Object, _stadiumActiveOn.Object, _clock);
    }

    private ScheduleGameCommand DefaultCommand() => new(
        SeasonBuilder.DefaultLeagueId, 2024,
        SeasonBuilder.DefaultHomeTeamId,
        SeasonBuilder.DefaultAwayTeamId,
        ScheduledGameBuilder.DefaultStadiumId,
        ScheduledGameBuilder.DefaultScheduledAt,
        GameType.RegularSeason);

    private void SetupHappyPath()
    {
        _containsTeam.Setup(h => h.HandleAsync(It.IsAny<DoesSeasonContainTeamQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ErrorOr<bool>)true);
        _stadiumActiveOn.Setup(h => h.HandleAsync(It.IsAny<WasStadiumActiveOnQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ErrorOr<bool>)true);
        _gameRepo.Setup(r => r.AddAsync(It.IsAny<DomainGame>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success);
        _unitOfWork.Setup(u => u.CommitAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success);
    }

    [Test]
    public async Task HandleAsync_ValidCommand_ReturnsScheduledGameId()
    {
        SetupHappyPath();

        var result = await _handler.HandleAsync(DefaultCommand());

        Assert.That(result.IsError, Is.False);
        Assert.That(result.Value.Value, Is.Not.EqualTo(Guid.Empty));
        _gameRepo.Verify(r => r.AddAsync(It.IsAny<DomainGame>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task HandleAsync_HomeTeamNotInSeason_ReturnsValidationError()
    {
        _containsTeam.Setup(h => h.HandleAsync(It.IsAny<DoesSeasonContainTeamQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ErrorOr<bool>)false);

        var result = await _handler.HandleAsync(DefaultCommand());

        Assert.That(result.IsError, Is.True);
        Assert.That(result.Errors[0].Type, Is.EqualTo(ErrorType.Validation));
    }

    [Test]
    public async Task HandleAsync_AwayTeamNotInSeason_ReturnsValidationError()
    {
        _containsTeam
            .Setup(h => h.HandleAsync(
                It.Is<DoesSeasonContainTeamQuery>(q => q.TeamId == SeasonBuilder.DefaultHomeTeamId),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((ErrorOr<bool>)true);
        _containsTeam
            .Setup(h => h.HandleAsync(
                It.Is<DoesSeasonContainTeamQuery>(q => q.TeamId == SeasonBuilder.DefaultAwayTeamId),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((ErrorOr<bool>)false);

        var result = await _handler.HandleAsync(DefaultCommand());

        Assert.That(result.IsError, Is.True);
        Assert.That(result.Errors[0].Type, Is.EqualTo(ErrorType.Validation));
    }

    [Test]
    public async Task HandleAsync_StadiumNotActive_ReturnsValidationError()
    {
        _containsTeam.Setup(h => h.HandleAsync(It.IsAny<DoesSeasonContainTeamQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ErrorOr<bool>)true);
        _stadiumActiveOn.Setup(h => h.HandleAsync(It.IsAny<WasStadiumActiveOnQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ErrorOr<bool>)false);

        var result = await _handler.HandleAsync(DefaultCommand());

        Assert.That(result.IsError, Is.True);
        Assert.That(result.Errors[0].Type, Is.EqualTo(ErrorType.Validation));
    }

    [Test]
    public async Task HandleAsync_HomeEqualsAway_ReturnsDomainError()
    {
        SetupHappyPath();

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
