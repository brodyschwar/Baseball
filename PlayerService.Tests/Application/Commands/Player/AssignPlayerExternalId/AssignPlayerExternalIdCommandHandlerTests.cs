using ErrorOr;
using Microsoft.Extensions.Time.Testing;
using Moq;
using PlayerService.Application.Abstractions.Repositories;
using PlayerService.Application.Commands.Player.AssignPlayerExternalId;
using PlayerService.Domain.Enums;
using PlayerService.Domain.ValueObjects;
using PlayerService.Tests.Builders;
using DomainPlayer = PlayerService.Domain.Player.Player;

namespace PlayerService.Tests.Application.Commands.Player.AssignPlayerExternalId;

public class AssignPlayerExternalIdCommandHandlerTests
{
    private static readonly FakeTimeProvider FakeTime =
        new(new DateTimeOffset(2026, 4, 8, 0, 0, 0, TimeSpan.Zero));

    private readonly Mock<IRepository<DomainPlayer, PlayerId>> _repositoryMock = new();
    private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();
    private readonly AssignPlayerExternalIdCommandHandler _handler;

    public AssignPlayerExternalIdCommandHandlerTests()
    {
        _handler = new AssignPlayerExternalIdCommandHandler(
            _repositoryMock.Object,
            _unitOfWorkMock.Object,
            FakeTime);
    }

    [Test]
    public async Task TestHandleAsync_WhenCommandIsValid_AssignsExternalIdAndCommits()
    {
        var player = PlayerBuilder.Active();
        var command = ValidCommands.AssignPlayerExternalId(player.Id);

        _repositoryMock
            .Setup(r => r.GetByIdAsync(player.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ErrorOr<DomainPlayer>)player);

        _unitOfWorkMock
            .Setup(u => u.CommitAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success);

        _unitOfWorkMock.Invocations.Clear();
        var result = await _handler.HandleAsync(command);

        Assert.That(result.IsError, Is.False);
        Assert.That(player.ExternalIds, Has.Member(command.ExternalId));
        _unitOfWorkMock.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task TestHandleAsync_WhenCommitReturnsUniqueViolation_ReturnsExternalIdConflict()
    {
        var player = PlayerBuilder.Active();
        var command = ValidCommands.AssignPlayerExternalId(player.Id);

        _repositoryMock
            .Setup(r => r.GetByIdAsync(player.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ErrorOr<DomainPlayer>)player);

        _unitOfWorkMock
            .Setup(u => u.CommitAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Error.Conflict("Persistence.UniqueViolation", "ux_player_external_ids_source_value"));

        var result = await _handler.HandleAsync(command);

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Type, Is.EqualTo(ErrorType.Conflict));
        Assert.That(result.FirstError.Code, Is.EqualTo("Player.ExternalIdConflict"));
    }

    [Test]
    public async Task TestHandleAsync_WhenPlayerNotFound_ReturnsError()
    {
        var playerId = PlayerId.New();
        var command = ValidCommands.AssignPlayerExternalId(playerId);

        var notFound = Error.NotFound("Player.NotFound", "missing");
        _repositoryMock
            .Setup(r => r.GetByIdAsync(playerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(notFound);

        _unitOfWorkMock.Invocations.Clear();
        var result = await _handler.HandleAsync(command);

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError, Is.EqualTo(notFound));
        _unitOfWorkMock.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task TestHandleAsync_WhenSamePlayerAlreadyHasSourceWithDifferentValue_ReturnsDomainConflictAndDoesNotCommit()
    {
        // Domain-level conflict: same player already has a value for this source.
        // Distinct from the persistence-level unique violation (cross-player, same source+value).
        var player = PlayerBuilder.Active();
        player.AssignExternalId(new PlayerExternalId(PlayerExternalIdSource.MlbStatsApi, "existing-id"));
        player.ClearDomainEvents();

        var command = new AssignPlayerExternalIdCommand(
            PlayerId: player.Id,
            ExternalId: new PlayerExternalId(PlayerExternalIdSource.MlbStatsApi, "different-id"));

        _repositoryMock
            .Setup(r => r.GetByIdAsync(player.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ErrorOr<DomainPlayer>)player);

        var result = await _handler.HandleAsync(command);

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Type, Is.EqualTo(ErrorType.Conflict));
        Assert.That(result.FirstError.Code, Is.EqualTo("Player.ExternalIdSourceTaken"));
        _unitOfWorkMock.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
