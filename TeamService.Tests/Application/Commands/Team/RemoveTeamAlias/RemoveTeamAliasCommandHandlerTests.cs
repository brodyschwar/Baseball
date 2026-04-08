using ErrorOr;
using Microsoft.Extensions.Time.Testing;
using Moq;
using TeamService.Application.Abstractions.Repositories;
using TeamService.Application.Commands.Team.RemoveTeamAlias;
using TeamService.Domain.ValueObjects;
using TeamServiceTests.Builders;
using DomainTeam = TeamService.Domain.Team.Team;

namespace TeamServiceTests.Application.Commands.Team.RemoveTeamAlias;

[TestFixture]
public class RemoveTeamAliasCommandHandlerTests
{
    private static readonly FakeTimeProvider FakeTime =
        new(new DateTimeOffset(2026, 4, 8, 0, 0, 0, TimeSpan.Zero));

    private Mock<IRepository<DomainTeam, TeamId>> _repositoryMock = null!;
    private Mock<IUnitOfWork> _unitOfWorkMock = null!;
    private RemoveTeamAliasCommandHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _repositoryMock = new Mock<IRepository<DomainTeam, TeamId>>();
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _handler = new RemoveTeamAliasCommandHandler(
            _repositoryMock.Object, _unitOfWorkMock.Object, FakeTime);
    }

    [Test]
    public async Task HandleAsync_ValidCommand_ShouldRemoveAliasAndCommit()
    {
        // Arrange
        var team = TeamBuilder.RedSox();
        var addResult = team.AddAlias("Sox");
        team.ClearDomainEvents();
        var aliasId = addResult.Value;

        var command = new RemoveTeamAliasCommand(team.Id, aliasId);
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
        Assert.That(team.Aliases.Any(a => a.Id.Equals(aliasId)), Is.False);
        _unitOfWorkMock.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task HandleAsync_RemovePrimaryAlias_ShouldReturnError()
    {
        // Arrange
        var team = TeamBuilder.RedSox();
        var primaryAlias = team.Aliases.Single(a => a.IsPrimary);

        var command = new RemoveTeamAliasCommand(team.Id, primaryAlias.Id);
        _repositoryMock
            .Setup(r => r.GetByIdAsync(team.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ErrorOr<DomainTeam>)team);

        // Act
        var result = await _handler.HandleAsync(command);

        // Assert
        Assert.That(result.IsError, Is.True);
        _unitOfWorkMock.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
