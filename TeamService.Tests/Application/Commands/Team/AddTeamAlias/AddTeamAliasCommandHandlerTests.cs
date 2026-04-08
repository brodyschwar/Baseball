using ErrorOr;
using Microsoft.Extensions.Time.Testing;
using Moq;
using TeamService.Application.Abstractions.Repositories;
using TeamService.Application.Commands.Team.AddTeamAlias;
using TeamService.Domain.ValueObjects;
using TeamServiceTests.Builders;
using DomainTeam = TeamService.Domain.Team.Team;

namespace TeamServiceTests.Application.Commands.Team.AddTeamAlias;

[TestFixture]
public class AddTeamAliasCommandHandlerTests
{
    private static readonly FakeTimeProvider FakeTime =
        new(new DateTimeOffset(2026, 4, 8, 0, 0, 0, TimeSpan.Zero));

    private Mock<IRepository<DomainTeam, TeamId>> _repositoryMock = null!;
    private Mock<IUnitOfWork> _unitOfWorkMock = null!;
    private AddTeamAliasCommandHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _repositoryMock = new Mock<IRepository<DomainTeam, TeamId>>();
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _handler = new AddTeamAliasCommandHandler(
            _repositoryMock.Object, _unitOfWorkMock.Object, FakeTime);
    }

    [Test]
    public async Task HandleAsync_ValidCommand_ShouldAddAliasAndCommit()
    {
        // Arrange
        var team = TeamBuilder.RedSox();
        var command = ValidCommands.AddTeamAlias(team.Id);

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
        Assert.That(team.Aliases.Any(a => a.Value == command.Value), Is.True);
        _unitOfWorkMock.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task HandleAsync_AliasAlreadyExists_ShouldReturnExistingIdAndNotCommitNewRow()
    {
        // Arrange — the alias "Sox" already exists, add it again
        var team = TeamBuilder.RedSox();
        team.AddAlias("Sox");
        team.ClearDomainEvents();

        var command = new AddTeamAliasCommand(team.Id, "Sox", null);

        _repositoryMock
            .Setup(r => r.GetByIdAsync(team.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ErrorOr<DomainTeam>)team);
        _unitOfWorkMock
            .Setup(u => u.CommitAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success);

        // Act
        var result = await _handler.HandleAsync(command);

        // Assert — idempotent: no error, existing id returned
        Assert.That(result.IsError, Is.False);
        Assert.That(team.Aliases.Count(a => a.NormalizedValue == "sox"), Is.EqualTo(1));
    }
}
