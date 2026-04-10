using ErrorOr;
using Microsoft.Extensions.Time.Testing;
using Moq;
using SeasonService.Application.Abstractions.Messaging;
using SeasonService.Application.Abstractions.Repositories;
using SeasonService.Application.Queries;
using SeasonService.Application.ScheduledGame.RescheduleGame;
using SeasonService.Domain.ValueObjects;
using SeasonServiceTests.Builders;

namespace SeasonServiceTests.Application.ScheduledGame;

[TestFixture]
public class RescheduleGameCommandHandlerTests
{
    private Mock<IRepository<SeasonService.Domain.ScheduledGame.ScheduledGame, ScheduledGameId>> _gameRepo = null!;
    private Mock<IUnitOfWork> _unitOfWork = null!;
    private Mock<IQueryHandler<WasStadiumActiveOnQuery, bool>> _stadiumActiveOn = null!;
    private FakeTimeProvider _clock = null!;
    private RescheduleGameCommandHandler _handler = null!;

    private static readonly DateTimeOffset NewTime =
        new(2024, 8, 15, 18, 0, 0, TimeSpan.Zero);

    [SetUp]
    public void SetUp()
    {
        _gameRepo       = new Mock<IRepository<SeasonService.Domain.ScheduledGame.ScheduledGame, ScheduledGameId>>();
        _unitOfWork     = new Mock<IUnitOfWork>();
        _stadiumActiveOn = new Mock<IQueryHandler<WasStadiumActiveOnQuery, bool>>();
        _clock          = new FakeTimeProvider();

        _handler = new RescheduleGameCommandHandler(
            _gameRepo.Object, _unitOfWork.Object, _stadiumActiveOn.Object, _clock);
    }

    [Test]
    public async Task HandleAsync_ValidReschedule_UpdatesScheduledAt()
    {
        var game = ScheduledGameBuilder.Scheduled();
        _gameRepo.Setup(r => r.GetByIdAsync(It.IsAny<ScheduledGameId>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(game);
        _stadiumActiveOn.Setup(h => h.HandleAsync(It.IsAny<WasStadiumActiveOnQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ErrorOr<bool>)true);
        _unitOfWork.Setup(u => u.CommitAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success);

        var result = await _handler.HandleAsync(new RescheduleGameCommand(game.Id, NewTime));

        Assert.That(result.IsError, Is.False);
        Assert.That(game.ScheduledAt, Is.EqualTo(NewTime));
    }

    [Test]
    public async Task HandleAsync_StadiumNotActiveOnNewDate_ReturnsValidationError()
    {
        var game = ScheduledGameBuilder.Scheduled();
        _gameRepo.Setup(r => r.GetByIdAsync(It.IsAny<ScheduledGameId>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(game);
        _stadiumActiveOn.Setup(h => h.HandleAsync(It.IsAny<WasStadiumActiveOnQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ErrorOr<bool>)false);

        var result = await _handler.HandleAsync(new RescheduleGameCommand(game.Id, NewTime));

        Assert.That(result.IsError, Is.True);
        Assert.That(result.Errors[0].Type, Is.EqualTo(ErrorType.Validation));
        _unitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task HandleAsync_CancelledGame_ReturnsDomainError()
    {
        var game = ScheduledGameBuilder.Scheduled();
        game.Cancel(_clock);
        _gameRepo.Setup(r => r.GetByIdAsync(It.IsAny<ScheduledGameId>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(game);
        _stadiumActiveOn.Setup(h => h.HandleAsync(It.IsAny<WasStadiumActiveOnQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ErrorOr<bool>)true);

        var result = await _handler.HandleAsync(new RescheduleGameCommand(game.Id, NewTime));

        Assert.That(result.IsError, Is.True);
        _unitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
