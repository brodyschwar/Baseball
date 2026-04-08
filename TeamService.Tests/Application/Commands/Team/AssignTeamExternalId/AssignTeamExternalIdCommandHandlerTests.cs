using ErrorOr;
using Microsoft.Extensions.Time.Testing;
using Moq;
using TeamService.Application.Abstractions.Repositories;
using TeamService.Application.Commands.Team.AssignTeamExternalId;
using TeamService.Domain.ValueObjects;
using TeamServiceTests.Builders;
using DomainTeam = TeamService.Domain.Team.Team;

namespace TeamServiceTests.Application.Commands.Team.AssignTeamExternalId;

[TestFixture]
public class AssignTeamExternalIdCommandHandlerTests
{
    private static readonly FakeTimeProvider FakeTime =
        new(new DateTimeOffset(2026, 4, 8, 0, 0, 0, TimeSpan.Zero));

    private Mock<IRepository<DomainTeam, TeamId>> _repositoryMock = null!;
    private Mock<IUnitOfWork> _unitOfWorkMock = null!;
    private AssignTeamExternalIdCommandHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _repositoryMock = new Mock<IRepository<DomainTeam, TeamId>>();
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _handler = new AssignTeamExternalIdCommandHandler(
            _repositoryMock.Object, _unitOfWorkMock.Object, FakeTime);
    }

    [Test]
    public async Task HandleAsync_ValidCommand_ShouldAssignExternalIdAndCommit()
    {
        // Arrange
        var team = TeamBuilder.RedSox();
        var command = ValidCommands.AssignTeamExternalId(team.Id);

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
        Assert.That(team.ExternalIds.Any(e => e.Source == command.ExternalId.Source), Is.True);
        _unitOfWorkMock.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task HandleAsync_CommitFailsWithUniqueViolation_ShouldReturnConflictError()
    {
        // Arrange
        var team = TeamBuilder.RedSox();
        var command = ValidCommands.AssignTeamExternalId(team.Id);

        _repositoryMock
            .Setup(r => r.GetByIdAsync(team.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ErrorOr<DomainTeam>)team);
        _unitOfWorkMock
            .Setup(u => u.CommitAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Error.Conflict(IUnitOfWork.UniqueViolationCode, "Unique constraint violated."));

        // Act
        var result = await _handler.HandleAsync(command);

        // Assert
        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Type, Is.EqualTo(ErrorType.Conflict));
        Assert.That(result.FirstError.Code, Is.EqualTo("Team.ExternalIdConflict"));
    }
}
