using ErrorOr;
using Microsoft.Extensions.Time.Testing;
using Moq;
using PlayerService.Application.Abstractions.Repositories;
using PlayerService.Application.Commands.Player.InsertPlayerStatusPeriod;
using PlayerService.Domain.Enums;
using PlayerService.Domain.ValueObjects;
using PlayerServiceTests.Builders;
using DomainPlayer = PlayerService.Domain.Player.Player;

namespace PlayerServiceTests.Application.Commands.Player.InsertPlayerStatusPeriod;

[TestFixture]
public class InsertPlayerStatusPeriodCommandHandlerTests
{
    private static readonly FakeTimeProvider FakeTime =
        new(new DateTimeOffset(2026, 4, 16, 0, 0, 0, TimeSpan.Zero));

    private Mock<IRepository<DomainPlayer, PlayerId>> _repositoryMock;
    private Mock<IUnitOfWork> _unitOfWorkMock;
    private InsertPlayerStatusPeriodCommandHandler _handler;

    [SetUp]
    public void SetUp()
    {
        _repositoryMock = new Mock<IRepository<DomainPlayer, PlayerId>>();
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _handler = new InsertPlayerStatusPeriodCommandHandler(
            _repositoryMock.Object, _unitOfWorkMock.Object, FakeTime);
    }

    [Test]
    public async Task TestHandleAsync_WhenCommandIsValid_InsertsStatusPeriodAndCommits()
    {
        var player = PlayerBuilder.Active();
        var command = new InsertPlayerStatusPeriodCommand(
            PlayerId: player.Id,
            Status: PlayerStatus.Inactive,
            EffectiveFrom: new DateOnly(2020, 6, 1),
            EffectiveTo: new DateOnly(2021, 3, 1));

        _repositoryMock
            .Setup(r => r.GetByIdAsync(player.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ErrorOr<DomainPlayer>)player);

        _unitOfWorkMock
            .Setup(u => u.CommitAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success);

        var result = await _handler.HandleAsync(command);

        Assert.That(result.IsError, Is.False);
        Assert.That(
            player.StatusHistory.Any(p => p.Status == PlayerStatus.Inactive
                && p.EffectiveFrom == command.EffectiveFrom
                && p.EffectiveTo == command.EffectiveTo),
            Is.True);
        _unitOfWorkMock.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task TestHandleAsync_WhenTailInsert_ReplacesOpenPeriodAndCommits()
    {
        var player = PlayerBuilder.Active();
        var command = new InsertPlayerStatusPeriodCommand(
            PlayerId: player.Id,
            Status: PlayerStatus.Inactive,
            EffectiveFrom: new DateOnly(2020, 6, 1),
            EffectiveTo: null);

        _repositoryMock
            .Setup(r => r.GetByIdAsync(player.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ErrorOr<DomainPlayer>)player);

        _unitOfWorkMock
            .Setup(u => u.CommitAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success);

        var result = await _handler.HandleAsync(command);

        Assert.That(result.IsError, Is.False);
        Assert.That(player.CurrentStatus, Is.EqualTo(PlayerStatus.Inactive));
        _unitOfWorkMock.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task TestHandleAsync_WhenPlayerNotFound_ReturnsNotFoundErrorAndDoesNotCommit()
    {
        var playerId = PlayerId.New();
        var command = ValidCommands.InsertPlayerStatusPeriod(playerId);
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
    public async Task TestHandleAsync_WhenEffectiveToBeforeEffectiveFrom_ReturnsDomainErrorAndDoesNotCommit()
    {
        var player = PlayerBuilder.Active();
        var command = new InsertPlayerStatusPeriodCommand(
            PlayerId: player.Id,
            Status: PlayerStatus.Inactive,
            EffectiveFrom: new DateOnly(2022, 6, 1),
            EffectiveTo: new DateOnly(2021, 1, 1)); // before effectiveFrom

        _repositoryMock
            .Setup(r => r.GetByIdAsync(player.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ErrorOr<DomainPlayer>)player);

        var result = await _handler.HandleAsync(command);

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("Player.InvalidStatusPeriodRange"));
        _unitOfWorkMock.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
