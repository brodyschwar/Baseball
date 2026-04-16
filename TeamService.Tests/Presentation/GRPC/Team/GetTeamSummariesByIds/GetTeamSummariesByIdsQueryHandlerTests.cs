using MockQueryable;
using Moq;
using TeamService.Infrastructure.Abstractions;
using TeamService.Infrastructure.Persistence.PersistenceModels;
using TeamService.Presentation.GRPC.Team.GetTeamSummariesByIds;

namespace TeamServiceTests.Presentation.GRPC.Team.GetTeamSummariesByIds;

[TestFixture]
public class GetTeamSummariesByIdsQueryHandlerTests
{
    private Mock<ITeamDbQueryContext> _dbMock = null!;
    private GetTeamSummariesByIdsQueryHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _dbMock  = new Mock<ITeamDbQueryContext>();
        _handler = new GetTeamSummariesByIdsQueryHandler(_dbMock.Object);
    }

    private void SetupIdentityPeriods(IEnumerable<TeamIdentityPeriodPersistenceModel> periods)
    {
        var mock = periods.BuildMock();
        _dbMock.Setup(d => d.IdentityPeriods).Returns(mock);
    }

    [Test]
    public async Task HandleAsync_MatchingIds_ReturnsSummariesForEachId()
    {
        var id1 = Guid.NewGuid();
        var id2 = Guid.NewGuid();
        SetupIdentityPeriods(
        [
            new TeamIdentityPeriodPersistenceModel { TeamId = id1, City = "Boston",  Nickname = "Red Sox", Abbreviation = "BOS", EffectiveTo = null, EffectiveFrom = new DateOnly(1901, 4, 26) },
            new TeamIdentityPeriodPersistenceModel { TeamId = id2, City = null,      Nickname = "Expos",   Abbreviation = "MON", EffectiveTo = null, EffectiveFrom = new DateOnly(1969, 4, 8)  }
        ]);

        var query  = new GetTeamSummariesByIdsQuery([id1, id2]);
        var result = await _handler.HandleAsync(query);

        Assert.That(result.IsError, Is.False);
        var teams = result.Value.Teams;
        Assert.That(teams, Has.Count.EqualTo(2));

        var bostonSummary = teams.Single(t => t.TeamId == id1.ToString());
        Assert.That(bostonSummary.CurrentFullName,     Is.EqualTo("Boston Red Sox"));
        Assert.That(bostonSummary.CurrentAbbreviation, Is.EqualTo("BOS"));
        Assert.That(bostonSummary.CurrentCity,         Is.EqualTo("Boston"));
        Assert.That(bostonSummary.CurrentNickname,     Is.EqualTo("Red Sox"));

        var exposSummary = teams.Single(t => t.TeamId == id2.ToString());
        Assert.That(exposSummary.CurrentFullName,      Is.EqualTo("Expos"));
        Assert.That(exposSummary.CurrentCity,          Is.EqualTo(string.Empty));
    }

    [Test]
    public async Task HandleAsync_NoMatchingIds_ReturnsEmptyList()
    {
        SetupIdentityPeriods([]);

        var query  = new GetTeamSummariesByIdsQuery([Guid.NewGuid()]);
        var result = await _handler.HandleAsync(query);

        Assert.That(result.IsError, Is.False);
        Assert.That(result.Value.Teams, Is.Empty);
    }

    [Test]
    public async Task HandleAsync_PartialMatch_ReturnsOnlyFoundSummaries()
    {
        var knownId   = Guid.NewGuid();
        var unknownId = Guid.NewGuid();
        SetupIdentityPeriods(
        [
            new TeamIdentityPeriodPersistenceModel { TeamId = knownId, City = "Chicago", Nickname = "Cubs", Abbreviation = "CHC", EffectiveTo = null, EffectiveFrom = new DateOnly(1876, 4, 25) }
        ]);

        var query  = new GetTeamSummariesByIdsQuery([knownId, unknownId]);
        var result = await _handler.HandleAsync(query);

        Assert.That(result.IsError, Is.False);
        Assert.That(result.Value.Teams, Has.Count.EqualTo(1));
        Assert.That(result.Value.Teams[0].TeamId, Is.EqualTo(knownId.ToString()));
    }

    [Test]
    public async Task HandleAsync_ExcludesClosedPeriods_ReturnsOnlyCurrentIdentity()
    {
        var teamId = Guid.NewGuid();
        SetupIdentityPeriods(
        [
            new TeamIdentityPeriodPersistenceModel { TeamId = teamId, City = "Montreal",   Nickname = "Expos",    Abbreviation = "MON", EffectiveFrom = new DateOnly(1969, 4, 8),  EffectiveTo = new DateOnly(2005, 4, 4) },
            new TeamIdentityPeriodPersistenceModel { TeamId = teamId, City = "Washington", Nickname = "Nationals", Abbreviation = "WSN", EffectiveFrom = new DateOnly(2005, 4, 4), EffectiveTo = null }
        ]);

        var query  = new GetTeamSummariesByIdsQuery([teamId]);
        var result = await _handler.HandleAsync(query);

        Assert.That(result.IsError, Is.False);
        Assert.That(result.Value.Teams, Has.Count.EqualTo(1));
        Assert.That(result.Value.Teams[0].CurrentFullName, Is.EqualTo("Washington Nationals"));
    }
}
