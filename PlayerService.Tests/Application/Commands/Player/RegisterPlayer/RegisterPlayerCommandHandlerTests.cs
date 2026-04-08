using ErrorOr;
using Microsoft.Extensions.Time.Testing;
using Moq;
using PlayerService.Application.Abstractions.Repositories;
using PlayerService.Application.Commands.Player.RegisterPlayer;
using PlayerService.Domain.ValueObjects;
using PlayerService.Tests.Builders;
using DomainPlayer = PlayerService.Domain.Player.Player;

namespace PlayerService.Tests.Application.Commands.Player.RegisterPlayer;

public class RegisterPlayerCommandHandlerTests
{
    private static readonly FakeTimeProvider FakeTime =
        new(new DateTimeOffset(2026, 4, 8, 0, 0, 0, TimeSpan.Zero));

    private readonly Mock<IRepository<DomainPlayer, PlayerId>> _repositoryMock = new();
    private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();
    private readonly RegisterPlayerCommandHandler _handler;

    public RegisterPlayerCommandHandlerTests()
    {
        _handler = new RegisterPlayerCommandHandler(
            _repositoryMock.Object,
            _unitOfWorkMock.Object,
            FakeTime);
    }

    [Test]
    public async Task TestHandleAsync_WhenCommandIsValid_RegistersPlayerAndReturnsId()
    {
        var command = ValidCommands.RegisterPlayer();

        _repositoryMock
            .Setup(r => r.AddAsync(It.IsAny<DomainPlayer>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success);

        _unitOfWorkMock
            .Setup(u => u.CommitAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success);

        _repositoryMock.Invocations.Clear();
        _unitOfWorkMock.Invocations.Clear();

        var result = await _handler.HandleAsync(command);

        Assert.That(result.IsError, Is.False);
        Assert.That(result.Value, Is.Not.EqualTo(default(PlayerId)));

        _repositoryMock.Verify(r => r.AddAsync(
            It.Is<DomainPlayer>(p => p.Name == command.Name),
            It.IsAny<CancellationToken>()), Times.Once);

        _unitOfWorkMock.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task TestHandleAsync_WhenCommitReturnsUniqueViolation_ReturnsExternalIdConflict()
    {
        var command = ValidCommands.RegisterPlayer();

        _repositoryMock
            .Setup(r => r.AddAsync(It.IsAny<DomainPlayer>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success);

        _unitOfWorkMock
            .Setup(u => u.CommitAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Error.Conflict("Persistence.UniqueViolation", "ux_player_external_ids_source_value"));

        var result = await _handler.HandleAsync(command);

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Type, Is.EqualTo(ErrorType.Conflict));
        Assert.That(result.FirstError.Code, Is.EqualTo("Player.ExternalIdConflict"));
    }

    [Test]
    public async Task TestHandleAsync_WhenRepositoryFails_ReturnsError()
    {
        var command = ValidCommands.RegisterPlayer();
        var repositoryError = Error.Failure("Repo.Error", "Failed to add");

        _repositoryMock
            .Setup(r => r.AddAsync(It.IsAny<DomainPlayer>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(repositoryError);

        _unitOfWorkMock.Invocations.Clear();

        var result = await _handler.HandleAsync(command);

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError, Is.EqualTo(repositoryError));
        _unitOfWorkMock.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task TestHandleAsync_WhenCommitFailsForOtherReason_PropagatesError()
    {
        var command = ValidCommands.RegisterPlayer();

        _repositoryMock
            .Setup(r => r.AddAsync(It.IsAny<DomainPlayer>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success);

        var commitError = Error.Failure("Commit.Error", "Failed to commit");
        _unitOfWorkMock
            .Setup(u => u.CommitAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(commitError);

        var result = await _handler.HandleAsync(command);

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError, Is.EqualTo(commitError));
    }
}
