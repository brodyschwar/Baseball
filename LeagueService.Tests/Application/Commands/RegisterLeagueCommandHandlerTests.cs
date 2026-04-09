using ErrorOr;
using LeagueService.Application.Abstractions.Repositories;
using LeagueService.Application.Commands.League.RegisterLeague;
using LeagueService.Domain.ValueObjects;
using Microsoft.Extensions.Time.Testing;
using Moq;
using DomainLeague = LeagueService.Domain.League.League;

namespace LeagueServiceTests.Application.Commands;

[TestFixture]
public class RegisterLeagueCommandHandlerTests
{
    private static readonly FakeTimeProvider FakeTime =
        new(new DateTimeOffset(2026, 4, 8, 0, 0, 0, TimeSpan.Zero));

    private Mock<IRepository<DomainLeague, LeagueId>> _repositoryMock = null!;
    private Mock<IUnitOfWork> _unitOfWorkMock = null!;
    private RegisterLeagueCommandHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _repositoryMock = new Mock<IRepository<DomainLeague, LeagueId>>();
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _handler = new RegisterLeagueCommandHandler(
            _repositoryMock.Object,
            _unitOfWorkMock.Object,
            FakeTime);
    }

    [Test]
    public async Task TestHandleAsync_WhenValid_RegistersLeagueAndReturnsId()
    {
        var command = new RegisterLeagueCommand("Major League Baseball", "MLB");

        _repositoryMock
            .Setup(r => r.AddAsync(It.IsAny<DomainLeague>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success);
        _unitOfWorkMock
            .Setup(u => u.CommitAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success);

        var result = await _handler.HandleAsync(command);

        Assert.That(result.IsError, Is.False);
        Assert.That(result.Value, Is.Not.EqualTo(default(LeagueId)));
        _repositoryMock.Verify(r => r.AddAsync(
            It.Is<DomainLeague>(l => l.Name == "Major League Baseball" && l.Abbreviation == "MLB"),
            It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWorkMock.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task TestHandleAsync_WhenDomainValidationFails_ReturnsValidationError()
    {
        var command = new RegisterLeagueCommand("", "MLB");

        var result = await _handler.HandleAsync(command);

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Type, Is.EqualTo(ErrorType.Validation));
        _repositoryMock.Verify(r => r.AddAsync(It.IsAny<DomainLeague>(), It.IsAny<CancellationToken>()), Times.Never);
        _unitOfWorkMock.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task TestHandleAsync_WhenCommitReturnsUniqueViolation_ReturnsAbbreviationConflict()
    {
        var command = new RegisterLeagueCommand("Major League Baseball", "MLB");

        _repositoryMock
            .Setup(r => r.AddAsync(It.IsAny<DomainLeague>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success);
        _unitOfWorkMock
            .Setup(u => u.CommitAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Error.Conflict(IUnitOfWork.UniqueViolationCode, "ix_leagues_abbreviation"));

        var result = await _handler.HandleAsync(command);

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Type, Is.EqualTo(ErrorType.Conflict));
        Assert.That(result.FirstError.Code, Is.EqualTo("League.AbbreviationConflict"));
    }

    [Test]
    public async Task TestHandleAsync_WhenCommitFailsForOtherReason_PropagatesError()
    {
        var command = new RegisterLeagueCommand("Major League Baseball", "MLB");
        var commitError = Error.Failure("Commit.Error", "Database unavailable");

        _repositoryMock
            .Setup(r => r.AddAsync(It.IsAny<DomainLeague>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success);
        _unitOfWorkMock
            .Setup(u => u.CommitAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(commitError);

        var result = await _handler.HandleAsync(command);

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError, Is.EqualTo(commitError));
    }
}
