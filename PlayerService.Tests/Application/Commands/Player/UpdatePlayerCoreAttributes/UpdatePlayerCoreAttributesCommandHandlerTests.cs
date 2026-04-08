using ErrorOr;
using Microsoft.Extensions.Time.Testing;
using Moq;
using PlayerService.Application.Abstractions.Repositories;
using PlayerService.Application.Commands.Player.UpdatePlayerCoreAttributes;
using PlayerService.Domain.ValueObjects;
using PlayerService.Tests.Builders;
using DomainPlayer = PlayerService.Domain.Player.Player;

namespace PlayerService.Tests.Application.Commands.Player.UpdatePlayerCoreAttributes;

public class UpdatePlayerCoreAttributesCommandHandlerTests
{
    private static readonly FakeTimeProvider FakeTime =
        new(new DateTimeOffset(2026, 4, 8, 0, 0, 0, TimeSpan.Zero));

    private readonly Mock<IRepository<DomainPlayer, PlayerId>> _repositoryMock = new();
    private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();
    private readonly UpdatePlayerCoreAttributesCommandHandler _handler;

    public UpdatePlayerCoreAttributesCommandHandlerTests()
    {
        _handler = new UpdatePlayerCoreAttributesCommandHandler(
            _repositoryMock.Object, _unitOfWorkMock.Object, FakeTime);
    }

    [Test]
    public async Task HandleAsync_ValidCommand_ShouldUpdatePlayerAndCommit()
    {
        // Arrange
        var player = PlayerBuilder.Active();
        var command = ValidCommands.UpdatePlayerCoreAttributes(player.Id);
        // Ensure debut date in command is >= player's DOB from builder (1994-07-05)
        command = command with { DebutDate = new DateOnly(2018, 1, 1) };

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
        Assert.That(player.Name, Is.EqualTo(command.Name));
        Assert.That(player.BirthCity, Is.EqualTo(command.BirthCity));
        Assert.That(player.HeightInches, Is.EqualTo(command.HeightInches));
        Assert.That(player.DebutDate, Is.EqualTo(command.DebutDate));

        _unitOfWorkMock.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task HandleAsync_PlayerNotFound_ShouldReturnError()
    {
        // Arrange
        var command = ValidCommands.UpdatePlayerCoreAttributes();
        var error = Error.NotFound("Player.NotFound", "Not found");

        _repositoryMock
            .Setup(r => r.GetByIdAsync(command.PlayerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ErrorOr<DomainPlayer>)error);

        _unitOfWorkMock.Invocations.Clear();

        // Act
        var result = await _handler.HandleAsync(command);

        // Assert
        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError, Is.EqualTo(error));
        _unitOfWorkMock.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task HandleAsync_CommitError_ShouldReturnError()
    {
        // Arrange
        var player = PlayerBuilder.Active();
        var command = ValidCommands.UpdatePlayerCoreAttributes(player.Id);
        // Ensure debut date in command is >= player's DOB from builder (1994-07-05)
        command = command with { DebutDate = new DateOnly(2018, 1, 1) };

        _repositoryMock
            .Setup(r => r.GetByIdAsync(player.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ErrorOr<DomainPlayer>)player);

        var commitError = Error.Failure("Commit.Error", "Fail");
        _unitOfWorkMock
            .Setup(u => u.CommitAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(commitError);

        // Act
        var result = await _handler.HandleAsync(command);

        // Assert
        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError, Is.EqualTo(commitError));
    }
}
