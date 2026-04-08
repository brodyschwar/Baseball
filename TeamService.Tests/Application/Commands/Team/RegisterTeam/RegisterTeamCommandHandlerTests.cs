using ErrorOr;
using Microsoft.Extensions.Time.Testing;
using Moq;
using TeamService.Application.Abstractions.Repositories;
using TeamService.Application.Commands.Team.RegisterTeam;
using TeamService.Domain.ValueObjects;
using TeamServiceTests.Builders;
using DomainTeam = TeamService.Domain.Team.Team;

namespace TeamServiceTests.Application.Commands.Team.RegisterTeam;

[TestFixture]
public class RegisterTeamCommandHandlerTests
{
    private static readonly FakeTimeProvider FakeTime =
        new(new DateTimeOffset(2026, 4, 8, 0, 0, 0, TimeSpan.Zero));

    private Mock<IRepository<DomainTeam, TeamId>> _repositoryMock = null!;
    private Mock<IUnitOfWork> _unitOfWorkMock = null!;
    private RegisterTeamCommandHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _repositoryMock = new Mock<IRepository<DomainTeam, TeamId>>();
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _handler = new RegisterTeamCommandHandler(
            _repositoryMock.Object, _unitOfWorkMock.Object, FakeTime);
    }

    [Test]
    public async Task HandleAsync_ValidCommand_ShouldRegisterTeamAndReturnId()
    {
        // Arrange
        var command = ValidCommands.RegisterTeam();
        _repositoryMock
            .Setup(r => r.AddAsync(It.IsAny<DomainTeam>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success);
        _unitOfWorkMock
            .Setup(u => u.CommitAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success);

        // Act
        var result = await _handler.HandleAsync(command);

        // Assert
        Assert.That(result.IsError, Is.False);
        Assert.That(result.Value.Value, Is.Not.EqualTo(Guid.Empty));
        _repositoryMock.Verify(r => r.AddAsync(It.IsAny<DomainTeam>(), It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWorkMock.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task HandleAsync_CommitFailsWithUniqueViolation_ShouldReturnConflictError()
    {
        // Arrange
        var command = ValidCommands.RegisterTeam();
        _repositoryMock
            .Setup(r => r.AddAsync(It.IsAny<DomainTeam>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success);
        _unitOfWorkMock
            .Setup(u => u.CommitAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Error.Conflict(IUnitOfWork.UniqueViolationCode, "Unique constraint violated."));

        // Act
        var result = await _handler.HandleAsync(command);

        // Assert
        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Type, Is.EqualTo(ErrorType.Conflict));
    }
}
