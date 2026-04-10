using ErrorOr;
using Microsoft.Extensions.Time.Testing;
using Moq;
using SeasonService.Application.Abstractions.ExternalServices;
using SeasonService.Application.Abstractions.Repositories;
using SeasonService.Application.Season.CreateSeason;
using SeasonService.Domain.ValueObjects;
using SeasonServiceTests.Builders;
using DomainSeason = SeasonService.Domain.Season.Season;

namespace SeasonServiceTests.Application.Season;

[TestFixture]
public class CreateSeasonCommandHandlerTests
{
    private Mock<ISeasonRepository> _seasonRepo = null!;
    private Mock<IUnitOfWork> _unitOfWork = null!;
    private Mock<ILeagueServiceClient> _leagueClient = null!;
    private FakeTimeProvider _clock = null!;
    private CreateSeasonCommandHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _seasonRepo   = new Mock<ISeasonRepository>();
        _unitOfWork   = new Mock<IUnitOfWork>();
        _leagueClient = new Mock<ILeagueServiceClient>();
        _clock        = new FakeTimeProvider();

        _handler = new CreateSeasonCommandHandler(
            _seasonRepo.Object, _unitOfWork.Object, _leagueClient.Object, _clock);
    }

    private CreateSeasonCommand DefaultCommand(int year = 2024) =>
        new(SeasonBuilder.DefaultLeagueId, year);

    [Test]
    public async Task HandleAsync_ValidCommand_CreatesSeason()
    {
        _leagueClient.Setup(c => c.LeagueExistsAsync(It.IsAny<LeagueId>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success);
        _seasonRepo.Setup(r => r.ExistsAsync(It.IsAny<SeasonId>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _seasonRepo.Setup(r => r.AddAsync(It.IsAny<DomainSeason>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success);
        _unitOfWork.Setup(u => u.CommitAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success);

        var result = await _handler.HandleAsync(DefaultCommand());

        Assert.That(result.IsError, Is.False);
        _seasonRepo.Verify(r => r.AddAsync(It.IsAny<DomainSeason>(), It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task HandleAsync_LeagueNotFound_ReturnsValidationError()
    {
        _leagueClient.Setup(c => c.LeagueExistsAsync(It.IsAny<LeagueId>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Error.NotFound());

        var result = await _handler.HandleAsync(DefaultCommand());

        Assert.That(result.IsError, Is.True);
        Assert.That(result.Errors[0].Type, Is.EqualTo(ErrorType.Validation));
        _seasonRepo.Verify(r => r.AddAsync(It.IsAny<DomainSeason>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task HandleAsync_DuplicateSeason_ReturnsConflictError()
    {
        _leagueClient.Setup(c => c.LeagueExistsAsync(It.IsAny<LeagueId>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success);
        _seasonRepo.Setup(r => r.ExistsAsync(It.IsAny<SeasonId>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var result = await _handler.HandleAsync(DefaultCommand());

        Assert.That(result.IsError, Is.True);
        Assert.That(result.Errors[0].Type, Is.EqualTo(ErrorType.Conflict));
        _unitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task HandleAsync_YearBelowMinimum_ReturnsDomainError()
    {
        _leagueClient.Setup(c => c.LeagueExistsAsync(It.IsAny<LeagueId>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success);
        _seasonRepo.Setup(r => r.ExistsAsync(It.IsAny<SeasonId>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Year 1799 is below DomainSeason.MinYear (1800)
        var result = await _handler.HandleAsync(DefaultCommand(1799));

        Assert.That(result.IsError, Is.True);
    }
}
