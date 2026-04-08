using ErrorOr;
using Moq;
using PlayerService.Application.Abstractions.Messaging;
using PlayerService.Application.Abstractions.Repositories;
using PlayerService.Application.Commands.Player.RegisterPlayer;
using PlayerService.Application.Queries.Player.FindPlayerByExternalId;
using PlayerService.Domain.ValueObjects;
using PlayerService.Tests.Builders;
using DomainPlayer = PlayerService.Domain.Player.Player;

namespace PlayerService.Tests.Application.Commands.Player.RegisterPlayer;

public class RegisterPlayerCommandHandlerTests
{
    private readonly Mock<IRepository<DomainPlayer, PlayerId>> _repositoryMock = new();
    private readonly Mock<IQueryHandler<FindPlayerByExternalIdQuery, FindPlayerByExternalIdResult>> _findByExternalIdMock = new();
    private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();
    private readonly RegisterPlayerCommandHandler _handler;

    public RegisterPlayerCommandHandlerTests()
    {
        _handler = new RegisterPlayerCommandHandler(
            _repositoryMock.Object,
            _findByExternalIdMock.Object,
            _unitOfWorkMock.Object);
    }

    [Test]
    public async Task HandleAsync_ValidCommand_ShouldRegisterPlayerAndReturnId()
    {
        // Arrange
        var command = ValidCommands.RegisterPlayer();

        foreach (var extId in command.InitialExternalIds)
        {
            _findByExternalIdMock
                .Setup(h => h.HandleAsync(
                    It.Is<FindPlayerByExternalIdQuery>(q => q.Source == extId.Source && q.Value == extId.Value),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(new FindPlayerByExternalIdResult(null));
        }

        _repositoryMock
            .Setup(r => r.AddAsync(It.IsAny<DomainPlayer>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success);

        _unitOfWorkMock
            .Setup(u => u.CommitAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success);

        _repositoryMock.Invocations.Clear();
        _unitOfWorkMock.Invocations.Clear();

        // Act
        var result = await _handler.HandleAsync(command);

        // Assert
        Assert.That(result.IsError, Is.False);
        Assert.That(result.Value, Is.Not.EqualTo(default(PlayerId)));

        _repositoryMock.Verify(r => r.AddAsync(
            It.Is<DomainPlayer>(p => p.Name == command.Name),
            It.IsAny<CancellationToken>()), Times.Once);

        _unitOfWorkMock.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task HandleAsync_DuplicateExternalId_ShouldReturnConflictError()
    {
        // Arrange
        var command = ValidCommands.RegisterPlayer();
        var existingOwnerId = PlayerId.New();
        var conflictingExtId = command.InitialExternalIds[0];

        _findByExternalIdMock
            .Setup(h => h.HandleAsync(
                It.Is<FindPlayerByExternalIdQuery>(q => q.Source == conflictingExtId.Source && q.Value == conflictingExtId.Value),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FindPlayerByExternalIdResult(existingOwnerId));

        _repositoryMock.Invocations.Clear();
        _unitOfWorkMock.Invocations.Clear();

        // Act
        var result = await _handler.HandleAsync(command);

        // Assert
        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Type, Is.EqualTo(ErrorType.Conflict));
        Assert.That(result.FirstError.Code, Is.EqualTo("Player.ExternalIdConflict"));

        _repositoryMock.Verify(r => r.AddAsync(It.IsAny<DomainPlayer>(), It.IsAny<CancellationToken>()), Times.Never);
        _unitOfWorkMock.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task HandleAsync_RepositoryError_ShouldReturnError()
    {
        // Arrange
        var command = ValidCommands.RegisterPlayer();

        _findByExternalIdMock
            .Setup(h => h.HandleAsync(It.IsAny<FindPlayerByExternalIdQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FindPlayerByExternalIdResult(null));

        var repositoryError = Error.Failure("Repo.Error", "Failed to add");
        _repositoryMock
            .Setup(r => r.AddAsync(It.IsAny<DomainPlayer>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(repositoryError);

        _unitOfWorkMock.Invocations.Clear();

        // Act
        var result = await _handler.HandleAsync(command);

        // Assert
        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError, Is.EqualTo(repositoryError));
        _unitOfWorkMock.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task HandleAsync_CommitError_ShouldReturnError()
    {
        // Arrange
        var command = ValidCommands.RegisterPlayer();

        _findByExternalIdMock
            .Setup(h => h.HandleAsync(It.IsAny<FindPlayerByExternalIdQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FindPlayerByExternalIdResult(null));

        _repositoryMock
            .Setup(r => r.AddAsync(It.IsAny<DomainPlayer>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success);

        var commitError = Error.Failure("Commit.Error", "Failed to commit");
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
