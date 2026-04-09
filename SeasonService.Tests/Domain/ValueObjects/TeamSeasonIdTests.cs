using SeasonService.Domain.ValueObjects;

namespace SeasonServiceTests.Domain.ValueObjects;

[TestFixture]
public class TeamSeasonIdTests
{
    [Test]
    public void TestEquality_WhenSameTeamAndSeason_AreEqual()
    {
        var teamId = TeamId.From(Guid.NewGuid());
        var seasonId = new SeasonId(LeagueId.From(Guid.NewGuid()), 2024);
        var id1 = new TeamSeasonId(teamId, seasonId);
        var id2 = new TeamSeasonId(teamId, seasonId);

        Assert.That(id1, Is.EqualTo(id2));
        Assert.That(id1 == id2, Is.True);
    }

    [Test]
    public void TestEquality_WhenDifferentTeam_AreNotEqual()
    {
        var seasonId = new SeasonId(LeagueId.From(Guid.NewGuid()), 2024);
        var id1 = new TeamSeasonId(TeamId.From(Guid.NewGuid()), seasonId);
        var id2 = new TeamSeasonId(TeamId.From(Guid.NewGuid()), seasonId);

        Assert.That(id1, Is.Not.EqualTo(id2));
    }

    [Test]
    public void TestEquality_WhenDifferentSeason_AreNotEqual()
    {
        var teamId = TeamId.From(Guid.NewGuid());
        var leagueId = LeagueId.From(Guid.NewGuid());
        var id1 = new TeamSeasonId(teamId, new SeasonId(leagueId, 2024));
        var id2 = new TeamSeasonId(teamId, new SeasonId(leagueId, 2025));

        Assert.That(id1, Is.Not.EqualTo(id2));
    }

    [Test]
    public void TestComponents_Accessible()
    {
        var teamGuid = Guid.NewGuid();
        var leagueGuid = Guid.NewGuid();
        var teamId = TeamId.From(teamGuid);
        var seasonId = new SeasonId(LeagueId.From(leagueGuid), 2024);
        var id = new TeamSeasonId(teamId, seasonId);

        Assert.That(id.TeamId.Value, Is.EqualTo(teamGuid));
        Assert.That(id.SeasonId.LeagueId.Value, Is.EqualTo(leagueGuid));
        Assert.That(id.SeasonId.Year, Is.EqualTo(2024));
    }
}
