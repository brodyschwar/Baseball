using Baseball.Contracts.Season.V1;
using MockQueryable;
using Moq;
using SeasonService.Infrastructure.Abstractions;
using SeasonService.Infrastructure.Persistence.PersistenceModels;
using SeasonService.Presentation.GRPC.Season.ListSeasonsByLeague;

namespace SeasonServiceTests.Presentation.GRPC.Season.ListSeasonsByLeague;

[TestFixture]
public class ListSeasonsByLeagueQueryHandlerTests
{
    private Mock<ISeasonDbQueryContext> _db = null!;
    private ListSeasonsByLeagueQueryHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _db = new Mock<ISeasonDbQueryContext>();
        _handler = new ListSeasonsByLeagueQueryHandler(_db.Object);
    }

    private static ListSeasonsByLeagueQuery DefaultQuery(Guid? leagueId = null) =>
        new(leagueId ?? Guid.NewGuid());

    private void SetupSeasons(IEnumerable<SeasonPersistenceModel> seasons)
    {
        var queryable = seasons.AsQueryable().BuildMock();
        _db.Setup(d => d.Seasons).Returns(queryable);
    }

    [Test]
    public async Task HandleAsync_WhenSeasonsExist_ReturnsSummariesOrderedByYear()
    {
        var leagueId = Guid.NewGuid();
        var teamId1 = Guid.NewGuid();
        var teamId2 = Guid.NewGuid();

        SetupSeasons([
            new SeasonPersistenceModel
            {
                LeagueId = leagueId,
                Year = 2023,
                TeamSeasons =
                [
                    new TeamSeasonPersistenceModel { TeamId = teamId1, LeagueId = leagueId, Year = 2023 },
                    new TeamSeasonPersistenceModel { TeamId = teamId2, LeagueId = leagueId, Year = 2023 }
                ]
            },
            new SeasonPersistenceModel
            {
                LeagueId = leagueId,
                Year = 2024,
                TeamSeasons =
                [
                    new TeamSeasonPersistenceModel { TeamId = teamId1, LeagueId = leagueId, Year = 2024 }
                ]
            }
        ]);

        var result = await _handler.HandleAsync(DefaultQuery(leagueId));

        Assert.That(result.IsError, Is.False);
        Assert.That(result.Value.Seasons, Has.Count.EqualTo(2));

        var first = result.Value.Seasons[0];
        Assert.That(first.Year, Is.EqualTo(2023));
        Assert.That(first.LeagueId, Is.EqualTo(leagueId.ToString()));
        Assert.That(first.TeamCount, Is.EqualTo(2));

        var second = result.Value.Seasons[1];
        Assert.That(second.Year, Is.EqualTo(2024));
        Assert.That(second.TeamCount, Is.EqualTo(1));
    }

    [Test]
    public async Task HandleAsync_WhenNoSeasonsExist_ReturnsEmptyList()
    {
        SetupSeasons([]);

        var result = await _handler.HandleAsync(DefaultQuery());

        Assert.That(result.IsError, Is.False);
        Assert.That(result.Value.Seasons, Is.Empty);
    }

    [Test]
    public async Task HandleAsync_FiltersToRequestedLeagueOnly()
    {
        var targetLeagueId = Guid.NewGuid();
        var otherLeagueId  = Guid.NewGuid();

        SetupSeasons([
            new SeasonPersistenceModel { LeagueId = targetLeagueId, Year = 2024, TeamSeasons = [] },
            new SeasonPersistenceModel { LeagueId = otherLeagueId,  Year = 2024, TeamSeasons = [] }
        ]);

        var result = await _handler.HandleAsync(DefaultQuery(targetLeagueId));

        Assert.That(result.IsError, Is.False);
        Assert.That(result.Value.Seasons, Has.Count.EqualTo(1));
        Assert.That(result.Value.Seasons[0].LeagueId, Is.EqualTo(targetLeagueId.ToString()));
    }

    [Test]
    public async Task HandleAsync_WhenSeasonHasNoTeams_ReturnsTeamCountOfZero()
    {
        var leagueId = Guid.NewGuid();
        SetupSeasons([
            new SeasonPersistenceModel { LeagueId = leagueId, Year = 2024, TeamSeasons = [] }
        ]);

        var result = await _handler.HandleAsync(DefaultQuery(leagueId));

        Assert.That(result.IsError, Is.False);
        Assert.That(result.Value.Seasons[0].TeamCount, Is.EqualTo(0));
    }
}
