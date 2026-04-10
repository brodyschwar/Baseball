using ErrorOr;
using Microsoft.Extensions.Time.Testing;
using Moq;
using SeasonService.Application.Abstractions.Repositories;
using SeasonService.Application.ScheduledGame.CancelGame;
using SeasonService.Application.ScheduledGame.PostponeGame;
using SeasonService.Domain.ValueObjects;
using SeasonServiceTests.Builders;
using DomainGame = SeasonService.Domain.ScheduledGame.ScheduledGame;

namespace SeasonServiceTests.Application.ScheduledGame;

[TestFixture]
public class CancelAndPostponeGameCommandHandlerTests
{
    private Mock<IRepository<DomainGame, ScheduledGameId>> _gameRepo = null!;
    private Mock<IUnitOfWork> _unitOfWork = null!;
    private FakeTimeProvider _clock = null!;

    [SetUp]
    public void SetUp()
    {
        _gameRepo   = new Mock<IRepository<DomainGame, ScheduledGameId>>();
        _unitOfWork = new Mock<IUnitOfWork>();
        _clock      = new FakeTimeProvider();

        _unitOfWork.Setup(u => u.CommitAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success);
    }

    // ── CancelGame ────────────────────────────────────────────────────────────

    [Test]
    public async Task CancelGame_ScheduledGame_ReturnsSuccess()
    {
        var game = ScheduledGameBuilder.Scheduled();
        _gameRepo.Setup(r => r.GetByIdAsync(It.IsAny<ScheduledGameId>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(game);

        var handler = new CancelGameCommandHandler(_gameRepo.Object, _unitOfWork.Object, _clock);
        var result  = await handler.HandleAsync(new CancelGameCommand(game.Id));

        Assert.That(result.IsError, Is.False);
        Assert.That(game.Status, Is.EqualTo(SeasonService.Domain.Enums.GameStatus.Cancelled));
    }

    [Test]
    public async Task CancelGame_AlreadyCancelled_ReturnsError()
    {
        var game = ScheduledGameBuilder.Scheduled();
        game.Cancel(_clock);
        _gameRepo.Setup(r => r.GetByIdAsync(It.IsAny<ScheduledGameId>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(game);

        var handler = new CancelGameCommandHandler(_gameRepo.Object, _unitOfWork.Object, _clock);
        var result  = await handler.HandleAsync(new CancelGameCommand(game.Id));

        Assert.That(result.IsError, Is.True);
        _unitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task CancelGame_GameNotFound_ReturnsError()
    {
        _gameRepo.Setup(r => r.GetByIdAsync(It.IsAny<ScheduledGameId>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Error.NotFound());

        var handler = new CancelGameCommandHandler(_gameRepo.Object, _unitOfWork.Object, _clock);
        var result  = await handler.HandleAsync(new CancelGameCommand(ScheduledGameId.New()));

        Assert.That(result.IsError, Is.True);
    }

    // ── PostponeGame ──────────────────────────────────────────────────────────

    [Test]
    public async Task PostponeGame_ScheduledGame_ReturnsSuccess()
    {
        var game = ScheduledGameBuilder.Scheduled();
        _gameRepo.Setup(r => r.GetByIdAsync(It.IsAny<ScheduledGameId>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(game);

        var handler = new PostponeGameCommandHandler(_gameRepo.Object, _unitOfWork.Object, _clock);
        var result  = await handler.HandleAsync(new PostponeGameCommand(game.Id));

        Assert.That(result.IsError, Is.False);
        Assert.That(game.Status, Is.EqualTo(SeasonService.Domain.Enums.GameStatus.Postponed));
    }

    [Test]
    public async Task PostponeGame_AlreadyCancelled_ReturnsError()
    {
        var game = ScheduledGameBuilder.Scheduled();
        game.Cancel(_clock);
        _gameRepo.Setup(r => r.GetByIdAsync(It.IsAny<ScheduledGameId>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(game);

        var handler = new PostponeGameCommandHandler(_gameRepo.Object, _unitOfWork.Object, _clock);
        var result  = await handler.HandleAsync(new PostponeGameCommand(game.Id));

        Assert.That(result.IsError, Is.True);
        _unitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
