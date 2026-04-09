using ErrorOr;
using LeagueService.Application.Abstractions.Repositories;
using LeagueService.Application.Commands.League.AddConference;
using LeagueService.Domain.ValueObjects;
using LeagueServiceTests.Builders;
using Microsoft.Extensions.Time.Testing;
using Moq;
using DomainLeague = LeagueService.Domain.League.League;

namespace LeagueServiceTests.Application.Commands;

[TestFixture]
public class AddConferenceCommandHandlerTests
{
    private static readonly FakeTimeProvider FakeTime =
        new(new DateTimeOffset(2026, 4, 8, 0, 0, 0, TimeSpan.Zero));

    private Mock<IRepository<DomainLeague, LeagueId>> _repositoryMock = null!;
    private Mock<IUnitOfWork> _unitOfWorkMock = null!;
    private AddConferenceCommandHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _repositoryMock = new Mock<IRepository<DomainLeague, LeagueId>>();
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _handler = new AddConferenceCommandHandler(
            _repositoryMock.Object,
            _unitOfWorkMock.Object,
            FakeTime);
    }

    [Test]
    public async Task TestHandleAsync_WhenValid_AddsConferenceAndReturnsId()
    {
        var (league, structureId) = LeagueBuilder.MlbWithStructure();
        var leagueId = league.Id;

        _repositoryMock
            .Setup(r => r.GetByIdAsync(leagueId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(league);
        _unitOfWorkMock
            .Setup(u => u.CommitAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success);

        var command = new AddConferenceCommand(leagueId, structureId, "American League");
        var result = await _handler.HandleAsync(command);

        Assert.That(result.IsError, Is.False);
        Assert.That(result.Value, Is.Not.EqualTo(default(ConferenceId)));
        _unitOfWorkMock.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task TestHandleAsync_WhenLeagueNotFound_ReturnsNotFoundError()
    {
        var leagueId = LeagueId.New();
        var structureId = LeagueStructureId.New();

        _repositoryMock
            .Setup(r => r.GetByIdAsync(leagueId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Error.NotFound("League.NotFound", "Not found"));

        var command = new AddConferenceCommand(leagueId, structureId, "AL");
        var result = await _handler.HandleAsync(command);

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Type, Is.EqualTo(ErrorType.NotFound));
        _unitOfWorkMock.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task TestHandleAsync_WhenStructureNotFound_ReturnsNotFoundError()
    {
        var (league, _) = LeagueBuilder.MlbWithStructure();
        var unknownStructureId = LeagueStructureId.New();

        _repositoryMock
            .Setup(r => r.GetByIdAsync(league.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(league);

        var command = new AddConferenceCommand(league.Id, unknownStructureId, "AL");
        var result = await _handler.HandleAsync(command);

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Type, Is.EqualTo(ErrorType.NotFound));
        _unitOfWorkMock.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task TestHandleAsync_WhenConferenceNameDuplicate_ReturnsConflictError()
    {
        var (league, structureId) = LeagueBuilder.MlbWithStructure();
        league.AddConference(structureId, "American League");
        league.ClearDomainEvents();

        _repositoryMock
            .Setup(r => r.GetByIdAsync(league.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(league);

        var command = new AddConferenceCommand(league.Id, structureId, "American League");
        var result = await _handler.HandleAsync(command);

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Type, Is.EqualTo(ErrorType.Conflict));
        _unitOfWorkMock.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
