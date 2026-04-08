using ErrorOr;
using Microsoft.Extensions.Time.Testing;
using Moq;
using PlayerService.Application.Abstractions.Repositories;
using PlayerService.Application.Commands.Player.AddPlayerAlias;
using PlayerService.Domain.ValueObjects;
using PlayerService.Tests.Builders;
using DomainPlayer = PlayerService.Domain.Player.Player;

namespace PlayerService.Tests.Application.Commands.Player.AddPlayerAlias;

public class AddPlayerAliasCommandHandlerTests
{
    private static readonly FakeTimeProvider FakeTime =
        new(new DateTimeOffset(2026, 4, 8, 0, 0, 0, TimeSpan.Zero));

    private readonly Mock<IRepository<DomainPlayer, PlayerId>> _repositoryMock = new();
    private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();
    private readonly AddPlayerAliasCommandHandler _handler;

    public AddPlayerAliasCommandHandlerTests()
    {
        _handler = new AddPlayerAliasCommandHandler(
            _repositoryMock.Object, _unitOfWorkMock.Object, FakeTime);
    }

    [Test]
    public async Task HandleAsync_ValidCommand_ShouldAddAliasAndCommit()
    {
        // Arrange
        var player = PlayerBuilder.Active();
        var command = ValidCommands.AddPlayerAlias(player.Id);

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
        Assert.That(player.Aliases.Any(a => a.Value == command.Value), Is.True);
        _unitOfWorkMock.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
