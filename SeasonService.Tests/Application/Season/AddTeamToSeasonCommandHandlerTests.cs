using ErrorOr;
using Moq;
using SeasonService.Application.Abstractions.ExternalServices;
using SeasonService.Application.Abstractions.Repositories;
using SeasonService.Application.Season.AddTeamToSeason;
using SeasonService.Domain.ValueObjects;
using SeasonServiceTests.Builders;
using DomainSeason = SeasonService.Domain.Season.Season;

namespace SeasonServiceTests.Application.Season;

[TestFixture]
public class AddTeamToSeasonCommandHandlerTests
{
    private Mock<ISeasonRepository> _seasonRepo = null!;
    private Mock<IUnitOfWork> _unitOfWork = null!;
    private Mock<ILeagueServiceClient> _leagueClient = null!;
    private Mock<ITeamServiceClient> _teamClient = null!;
    private AddTeamToSeasonCommandHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _seasonRepo   = new Mock<ISeasonRepository>();
        _unitOfWork   = new Mock<IUnitOfWork>();
        _leagueClient = new Mock<ILeagueServiceClient>();
        _teamClient   = new Mock<ITeamServiceClient>();

        _handler = new AddTeamToSeasonCommandHandler(
            _seasonRepo.Object, _unitOfWork.Object, _leagueClient.Object, _teamClient.Object);
    }

    private AddTeamToSeasonCommand DefaultCommand() => new(
        SeasonBuilder.DefaultLeagueId, 2024,
        SeasonBuilder.DefaultHomeTeamId,
        SeasonBuilder.DefaultDivisionId);

    private void SetupHappyPath(DomainSeason season)
    {
        _teamClient.Setup(c => c.TeamExistsAsync(It.IsAny<TeamId>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success);
        _leagueClient.Setup(c => c.GetDivisionAsync(It.IsAny<DivisionId>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DivisionDetail(
                SeasonBuilder.DefaultDivisionId,
                SeasonBuilder.DefaultConferenceId,
                SeasonBuilder.DefaultLeagueId));
        _seasonRepo.Setup(r => r.GetByIdAsync(It.IsAny<SeasonId>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(season);
        _unitOfWork.Setup(u => u.CommitAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success);
    }

    [Test]
    public async Task HandleAsync_ValidCommand_AddsTeamAndCommits()
    {
        var season = SeasonBuilder.Empty(2024);
        season.ClearDomainEvents();
        SetupHappyPath(season);

        var result = await _handler.HandleAsync(DefaultCommand());

        Assert.That(result.IsError, Is.False);
        Assert.That(season.ContainsTeam(SeasonBuilder.DefaultHomeTeamId), Is.True);
        _unitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task HandleAsync_TeamNotFound_ReturnsValidationError()
    {
        _teamClient.Setup(c => c.TeamExistsAsync(It.IsAny<TeamId>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Error.NotFound());

        var result = await _handler.HandleAsync(DefaultCommand());

        Assert.That(result.IsError, Is.True);
        Assert.That(result.Errors[0].Type, Is.EqualTo(ErrorType.Validation));
    }

    [Test]
    public async Task HandleAsync_DivisionNotFound_ReturnsValidationError()
    {
        _teamClient.Setup(c => c.TeamExistsAsync(It.IsAny<TeamId>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success);
        _leagueClient.Setup(c => c.GetDivisionAsync(It.IsAny<DivisionId>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Error.NotFound());

        var result = await _handler.HandleAsync(DefaultCommand());

        Assert.That(result.IsError, Is.True);
        Assert.That(result.Errors[0].Type, Is.EqualTo(ErrorType.Validation));
    }

    [Test]
    public async Task HandleAsync_DivisionLeagueMismatch_ReturnsValidationError()
    {
        var wrongLeagueId = LeagueId.From(Guid.NewGuid());
        _teamClient.Setup(c => c.TeamExistsAsync(It.IsAny<TeamId>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success);
        _leagueClient.Setup(c => c.GetDivisionAsync(It.IsAny<DivisionId>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DivisionDetail(
                SeasonBuilder.DefaultDivisionId,
                SeasonBuilder.DefaultConferenceId,
                wrongLeagueId)); // different league

        var result = await _handler.HandleAsync(DefaultCommand());

        Assert.That(result.IsError, Is.True);
        Assert.That(result.Errors[0].Type, Is.EqualTo(ErrorType.Validation));
    }

    [Test]
    public async Task HandleAsync_TeamAlreadyInSeason_ReturnsConflictError()
    {
        var season = SeasonBuilder.Empty(2024);
        season.AddTeam(SeasonBuilder.DefaultHomeTeamId, SeasonBuilder.DefaultDivisionId,
            SeasonBuilder.DefaultConferenceId);
        season.ClearDomainEvents();
        SetupHappyPath(season);

        var result = await _handler.HandleAsync(DefaultCommand());

        Assert.That(result.IsError, Is.True);
        _unitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
