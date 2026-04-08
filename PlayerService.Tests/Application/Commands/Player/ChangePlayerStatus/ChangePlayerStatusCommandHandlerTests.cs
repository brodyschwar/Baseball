using ErrorOr;
using Microsoft.Extensions.Time.Testing;
using Moq;
using PlayerService.Application.Abstractions.Repositories;
using PlayerService.Application.Commands.Player.ChangePlayerStatus;
using PlayerService.Domain.Enums;
using PlayerService.Domain.ValueObjects;
using PlayerService.Tests.Builders;
using DomainPlayer = PlayerService.Domain.Player.Player;

namespace PlayerService.Tests.Application.Commands.Player.ChangePlayerStatus;

public class ChangePlayerStatusCommandHandlerTests
{
    private static readonly FakeTimeProvider FakeTime =
        new(new DateTimeOffset(2026, 4, 8, 0, 0, 0, TimeSpan.Zero));

    private readonly Mock<IRepository<DomainPlayer, PlayerId>> _repositoryMock = new();
    private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();
    private readonly ChangePlayerStatusCommandHandler _handler;

    public ChangePlayerStatusCommandHandlerTests()
    {
        _handler = new ChangePlayerStatusCommandHandler(
            _repositoryMock.Object, _unitOfWorkMock.Object, FakeTime);
    }

    [Test]
    public async Task HandleAsync_ValidCommand_ShouldChangeStatusAndCommit()
    {
        var player = PlayerBuilder.Active();
        var command = ValidCommands.ChangePlayerStatus(player.Id);
        command = command with { EffectiveFrom = player.StatusHistory.First().EffectiveFrom.AddDays(1) };

        _repositoryMock
            .Setup(r => r.GetByIdAsync(player.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ErrorOr<DomainPlayer>)player);

        _unitOfWorkMock
            .Setup(u => u.CommitAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success);

        var result = await _handler.HandleAsync(command);

        Assert.That(result.IsError, Is.False);
        Assert.That(player.CurrentStatus, Is.EqualTo(command.NewStatus));
        _unitOfWorkMock.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task TestHandleAsync_WhenPlayerNotFound_ReturnsNotFoundError()
    {
        _repositoryMock.Invocations.Clear();
        _unitOfWorkMock.Invocations.Clear();

        var playerId = PlayerId.New();
        var command = ValidCommands.ChangePlayerStatus(playerId);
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
    public async Task TestHandleAsync_WhenPlayerIsDeceased_ReturnsDomainErrorAndDoesNotCommit()
    {
        _repositoryMock.Invocations.Clear();
        _unitOfWorkMock.Invocations.Clear();

        var player = PlayerBuilder.Deceased();
        var command = new ChangePlayerStatusCommand(
            PlayerId: player.Id,
            NewStatus: PlayerStatus.Active,
            EffectiveFrom: new DateOnly(1941, 6, 3));

        _repositoryMock
            .Setup(r => r.GetByIdAsync(player.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ErrorOr<DomainPlayer>)player);

        var result = await _handler.HandleAsync(command);

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("Player.InvalidStatusTransition"));
        _unitOfWorkMock.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
