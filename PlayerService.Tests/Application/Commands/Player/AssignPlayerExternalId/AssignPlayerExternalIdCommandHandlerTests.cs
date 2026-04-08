using ErrorOr;
using Moq;
using PlayerService.Application.Abstractions.Messaging;
using PlayerService.Application.Abstractions.Repositories;
using PlayerService.Application.Commands.Player.AssignPlayerExternalId;
using PlayerService.Application.Queries.Player.FindPlayerByExternalId;
using PlayerService.Domain.ValueObjects;
using PlayerService.Tests.Builders;
using DomainPlayer = PlayerService.Domain.Player.Player;

namespace PlayerService.Tests.Application.Commands.Player.AssignPlayerExternalId;

public class AssignPlayerExternalIdCommandHandlerTests
{
    private readonly Mock<IRepository<DomainPlayer, PlayerId>> _repositoryMock = new();
    private readonly Mock<IQueryHandler<FindPlayerByExternalIdQuery, FindPlayerByExternalIdResult>> _findByExternalIdMock = new();
    private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();
    private readonly AssignPlayerExternalIdCommandHandler _handler;

    public AssignPlayerExternalIdCommandHandlerTests()
    {
        _handler = new AssignPlayerExternalIdCommandHandler(
            _repositoryMock.Object,
            _findByExternalIdMock.Object,
            _unitOfWorkMock.Object);
    }

    [Test]
    public async Task HandleAsync_ValidCommand_ShouldAssignExternalIdAndCommit()
    {
        // Arrange
        var player = PlayerBuilder.Active();
        var command = ValidCommands.AssignPlayerExternalId(player.Id);

        _findByExternalIdMock
            .Setup(h => h.HandleAsync(It.IsAny<FindPlayerByExternalIdQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FindPlayerByExternalIdResult(null));

        _repositoryMock
            .Setup(r => r.GetByIdAsync(player.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ErrorOr<DomainPlayer>)player);

        _unitOfWorkMock
            .Setup(u => u.CommitAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success);

        // Act
        _unitOfWorkMock.Invocations.Clear();
        var result = await _handler.HandleAsync(command);

        // Assert
        Assert.That(result.IsError, Is.False);
        Assert.That(player.ExternalIds, Has.Member(command.ExternalId));
        // Verify only one commit was performed (by the handler)
        _unitOfWorkMock.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task HandleAsync_ExternalIdConflict_ShouldReturnError()
    {
        // Arrange
        var player = PlayerBuilder.Active();
        var otherPlayerId = PlayerId.New();
        var command = ValidCommands.AssignPlayerExternalId(player.Id);

        _findByExternalIdMock
            .Setup(h => h.HandleAsync(It.IsAny<FindPlayerByExternalIdQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FindPlayerByExternalIdResult(otherPlayerId));

        // Act
        var result = await _handler.HandleAsync(command);

        // Assert
        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("Player.ExternalIdConflict"));
        _repositoryMock.Verify(r => r.GetByIdAsync(It.IsAny<PlayerId>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task HandleAsync_PlayerAlreadyOwnsExternalId_ShouldContinueAndSucceed()
    {
        // Arrange
        var player = PlayerBuilder.Active();
        var command = ValidCommands.AssignPlayerExternalId(player.Id);

        _findByExternalIdMock
            .Setup(h => h.HandleAsync(It.IsAny<FindPlayerByExternalIdQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FindPlayerByExternalIdResult(player.Id));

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
    }
}
