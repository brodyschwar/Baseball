using ErrorOr;
using Microsoft.Extensions.Time.Testing;
using Moq;
using PlayerService.Application.Abstractions.Repositories;
using PlayerService.Application.Commands.Player.RemovePlayerStatusPeriod;
using PlayerService.Domain.Enums;
using PlayerService.Domain.ValueObjects;
using PlayerServiceTests.Builders;
using DomainPlayer = PlayerService.Domain.Player.Player;

namespace PlayerServiceTests.Application.Commands.Player.RemovePlayerStatusPeriod;

[TestFixture]
public class RemovePlayerStatusPeriodCommandHandlerTests
{
    private static readonly FakeTimeProvider FakeTime =
        new(new DateTimeOffset(2026, 4, 16, 0, 0, 0, TimeSpan.Zero));

    private Mock<IRepository<DomainPlayer, PlayerId>> _repositoryMock;
    private Mock<IUnitOfWork> _unitOfWorkMock;
    private RemovePlayerStatusPeriodCommandHandler _handler;

    [SetUp]
    public void SetUp()
    {
        _repositoryMock = new Mock<IRepository<DomainPlayer, PlayerId>>();
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _handler = new RemovePlayerStatusPeriodCommandHandler(
            _repositoryMock.Object, _unitOfWorkMock.Object, FakeTime);
    }

    [Test]
    public async Task TestHandleAsync_WhenCommandIsValid_RemovesStatusPeriodAndCommits()
    {
        // Build a player with an interior Inactive period that can be removed:
        // Active[2018-03-29, 2020-06-01) | Inactive[2020-06-01, 2021-03-01) | Active[2021-03-01, ∞)
        var player = PlayerBuilder.Active();
        player.ChangeStatus(PlayerStatus.Inactive, new DateOnly(2020, 6, 1));
        player.ChangeStatus(PlayerStatus.Active, new DateOnly(2021, 3, 1));
        player.ClearDomainEvents();

        var inactivePeriod = player.StatusHistory
            .Single(p => p.Status == PlayerStatus.Inactive);

        var command = new RemovePlayerStatusPeriodCommand(
            PlayerId: player.Id,
            PeriodId: inactivePeriod.Id);

        _repositoryMock
            .Setup(r => r.GetByIdAsync(player.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ErrorOr<DomainPlayer>)player);

        _unitOfWorkMock
            .Setup(u => u.CommitAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success);

        var result = await _handler.HandleAsync(command);

        Assert.That(result.IsError, Is.False);
        Assert.That(player.StatusHistory.Any(p => p.Status == PlayerStatus.Inactive), Is.False);
        _unitOfWorkMock.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task TestHandleAsync_WhenPlayerNotFound_ReturnsNotFoundErrorAndDoesNotCommit()
    {
        var playerId = PlayerId.New();
        var command = ValidCommands.RemovePlayerStatusPeriod(playerId);
        var notFound = Error.NotFound("Player.NotFound", "missing");

        _repositoryMock
            .Setup(r => r.GetByIdAsync(playerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(notFound);

        var result = await _handler.HandleAsync(command);

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError, Is.EqualTo(notFound));
        _unitOfWorkMock.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task TestHandleAsync_WhenPeriodNotFound_ReturnsDomainErrorAndDoesNotCommit()
    {
        var player = PlayerBuilder.Active();
        var command = new RemovePlayerStatusPeriodCommand(
            PlayerId: player.Id,
            PeriodId: PlayerStatusPeriodId.New()); // unknown ID

        _repositoryMock
            .Setup(r => r.GetByIdAsync(player.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ErrorOr<DomainPlayer>)player);

        var result = await _handler.HandleAsync(command);

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("Player.StatusPeriodNotFound"));
        _unitOfWorkMock.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task TestHandleAsync_WhenOnlyOnePeriodExists_ReturnsDomainErrorAndDoesNotCommit()
    {
        var player = PlayerBuilder.Active();
        var onlyPeriod = player.StatusHistory.Single();
        var command = new RemovePlayerStatusPeriodCommand(
            PlayerId: player.Id,
            PeriodId: onlyPeriod.Id);

        _repositoryMock
            .Setup(r => r.GetByIdAsync(player.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ErrorOr<DomainPlayer>)player);

        var result = await _handler.HandleAsync(command);

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("Player.CannotRemoveOnlyStatusPeriod"));
        _unitOfWorkMock.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
