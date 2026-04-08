using ErrorOr;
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
    private readonly Mock<IRepository<DomainPlayer, PlayerId>> _repositoryMock = new();
    private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();
    private readonly ChangePlayerStatusCommandHandler _handler;

    public ChangePlayerStatusCommandHandlerTests()
    {
        _handler = new ChangePlayerStatusCommandHandler(_repositoryMock.Object, _unitOfWorkMock.Object);
    }

    [Test]
    public async Task HandleAsync_ValidCommand_ShouldChangeStatusAndCommit()
    {
        // Arrange
        var player = PlayerBuilder.Active();
        var command = ValidCommands.ChangePlayerStatus(player.Id);
        // Ensure command effective date is after the initial status period (which starts at player creation)
        command = command with { EffectiveFrom = player.StatusHistory.First().EffectiveFrom.AddDays(1) };

        _repositoryMock
            .Setup(r => r.GetByIdAsync(player.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ErrorOr<DomainPlayer>)player);

        _unitOfWorkMock
            .Setup(u => u.CommitAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success);

        // Act
        var result = await _handler.HandleAsync(command);

        // Assert
        Assert.That(result.IsError, Is.False);
        Assert.That(player.CurrentStatus, Is.EqualTo(command.NewStatus));
        _unitOfWorkMock.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
