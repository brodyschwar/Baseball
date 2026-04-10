using ErrorOr;
using Microsoft.Extensions.Time.Testing;
using Moq;
using SeasonService.Application.Abstractions.Messaging;
using SeasonService.Application.Abstractions.Repositories;
using SeasonService.Application.Queries;
using SeasonService.Application.Season.CreateSeason;
using SeasonService.Domain.ValueObjects;
using SeasonServiceTests.Builders;
using DomainSeason = SeasonService.Domain.Season.Season;

namespace SeasonServiceTests.Application.Season;

[TestFixture]
public class CreateSeasonCommandHandlerTests
{
    private Mock<IRepository<DomainSeason, SeasonId>> _seasonRepo = null!;
    private Mock<IUnitOfWork> _unitOfWork = null!;
    private Mock<IQueryHandler<LeagueExistsQuery, bool>> _leagueExists = null!;
    private Mock<IQueryHandler<SeasonExistsQuery, bool>> _seasonExists = null!;
    private FakeTimeProvider _clock = null!;
    private CreateSeasonCommandHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _seasonRepo   = new Mock<IRepository<DomainSeason, SeasonId>>();
        _unitOfWork   = new Mock<IUnitOfWork>();
        _leagueExists = new Mock<IQueryHandler<LeagueExistsQuery, bool>>();
        _seasonExists = new Mock<IQueryHandler<SeasonExistsQuery, bool>>();
        _clock        = new FakeTimeProvider();

        _handler = new CreateSeasonCommandHandler(
            _seasonRepo.Object, _unitOfWork.Object,
            _leagueExists.Object, _seasonExists.Object, _clock);
    }

    private CreateSeasonCommand DefaultCommand(int year = 2024) =>
        new(SeasonBuilder.DefaultLeagueId, year);

    [Test]
    public async Task HandleAsync_ValidCommand_CreatesSeason()
    {
        _leagueExists.Setup(h => h.HandleAsync(It.IsAny<LeagueExistsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ErrorOr<bool>)true);
        _seasonExists.Setup(h => h.HandleAsync(It.IsAny<SeasonExistsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ErrorOr<bool>)false);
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
        _leagueExists.Setup(h => h.HandleAsync(It.IsAny<LeagueExistsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ErrorOr<bool>)false);

        var result = await _handler.HandleAsync(DefaultCommand());

        Assert.That(result.IsError, Is.True);
        Assert.That(result.Errors[0].Type, Is.EqualTo(ErrorType.Validation));
        _seasonRepo.Verify(r => r.AddAsync(It.IsAny<DomainSeason>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task HandleAsync_DuplicateSeason_ReturnsConflictError()
    {
        _leagueExists.Setup(h => h.HandleAsync(It.IsAny<LeagueExistsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ErrorOr<bool>)true);
        _seasonExists.Setup(h => h.HandleAsync(It.IsAny<SeasonExistsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ErrorOr<bool>)true);

        var result = await _handler.HandleAsync(DefaultCommand());

        Assert.That(result.IsError, Is.True);
        Assert.That(result.Errors[0].Type, Is.EqualTo(ErrorType.Conflict));
        _unitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task HandleAsync_YearBelowMinimum_ReturnsDomainError()
    {
        _leagueExists.Setup(h => h.HandleAsync(It.IsAny<LeagueExistsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ErrorOr<bool>)true);
        _seasonExists.Setup(h => h.HandleAsync(It.IsAny<SeasonExistsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ErrorOr<bool>)false);

        // Year 1799 is below DomainSeason.MinYear (1800)
        var result = await _handler.HandleAsync(DefaultCommand(1799));

        Assert.That(result.IsError, Is.True);
    }
}
