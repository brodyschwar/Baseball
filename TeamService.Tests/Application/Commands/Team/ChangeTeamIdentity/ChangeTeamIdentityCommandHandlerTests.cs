using ErrorOr;
using Microsoft.Extensions.Time.Testing;
using Moq;
using TeamService.Application.Abstractions.Repositories;
using TeamService.Application.Commands.Team.ChangeTeamIdentity;
using TeamService.Domain.ValueObjects;
using TeamServiceTests.Builders;
using DomainTeam = TeamService.Domain.Team.Team;

namespace TeamServiceTests.Application.Commands.Team.ChangeTeamIdentity;

[TestFixture]
public class ChangeTeamIdentityCommandHandlerTests
{
    private static readonly FakeTimeProvider FakeTime =
        new(new DateTimeOffset(2026, 4, 8, 0, 0, 0, TimeSpan.Zero));

    private Mock<IRepository<DomainTeam, TeamId>> _repositoryMock = null!;
    private Mock<IUnitOfWork> _unitOfWorkMock = null!;
    private ChangeTeamIdentityCommandHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _repositoryMock = new Mock<IRepository<DomainTeam, TeamId>>();
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _handler = new ChangeTeamIdentityCommandHandler(
            _repositoryMock.Object, _unitOfWorkMock.Object, FakeTime);
    }

    [Test]
    public async Task HandleAsync_ValidCommand_ShouldChangeIdentityAndCommit()
    {
        // Arrange
        var team = TeamBuilder.Expos();
        var command = ValidCommands.ChangeTeamIdentity(team.Id);

        _repositoryMock
            .Setup(r => r.GetByIdAsync(team.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ErrorOr<DomainTeam>)team);
        _unitOfWorkMock
            .Setup(u => u.CommitAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success);

        // Act
        var result = await _handler.HandleAsync(command);

        // Assert
        Assert.That(result.IsError, Is.False);
        Assert.That(team.CurrentIdentity.Nickname, Is.EqualTo(command.Nickname));
        _unitOfWorkMock.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task HandleAsync_TeamNotFound_ShouldReturnNotFoundError()
    {
        // Arrange
        var unknownId = TeamId.New();
        var command = ValidCommands.ChangeTeamIdentity(unknownId);
        _repositoryMock
            .Setup(r => r.GetByIdAsync(unknownId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Error.NotFound("Team.NotFound", "not found"));

        // Act
        var result = await _handler.HandleAsync(command);

        // Assert
        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Type, Is.EqualTo(ErrorType.NotFound));
        _unitOfWorkMock.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
