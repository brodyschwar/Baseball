using SeasonService.Domain.ValueObjects;

namespace SeasonServiceTests.Domain.ValueObjects;

[TestFixture]
public class SeasonIdTests
{
    [Test]
    public void TestEquality_WhenSameLeagueIdAndYear_AreEqual()
    {
        var leagueId = LeagueId.From(Guid.NewGuid());
        var id1 = new SeasonId(leagueId, 2024);
        var id2 = new SeasonId(leagueId, 2024);

        Assert.That(id1, Is.EqualTo(id2));
        Assert.That(id1 == id2, Is.True);
    }

    [Test]
    public void TestEquality_WhenDifferentYear_AreNotEqual()
    {
        var leagueId = LeagueId.From(Guid.NewGuid());
        var id1 = new SeasonId(leagueId, 2024);
        var id2 = new SeasonId(leagueId, 2025);

        Assert.That(id1, Is.Not.EqualTo(id2));
        Assert.That(id1 == id2, Is.False);
    }

    [Test]
    public void TestEquality_WhenDifferentLeagueId_AreNotEqual()
    {
        var id1 = new SeasonId(LeagueId.From(Guid.NewGuid()), 2024);
        var id2 = new SeasonId(LeagueId.From(Guid.NewGuid()), 2024);

        Assert.That(id1, Is.Not.EqualTo(id2));
    }

    [Test]
    public void TestSeasonId_ComponentsAccessible()
    {
        var leagueGuid = Guid.NewGuid();
        var leagueId = LeagueId.From(leagueGuid);
        var id = new SeasonId(leagueId, 2024);

        Assert.That(id.LeagueId.Value, Is.EqualTo(leagueGuid));
        Assert.That(id.Year, Is.EqualTo(2024));
    }

    [Test]
    public void TestHashCode_WhenEqual_SameHashCode()
    {
        var leagueId = LeagueId.From(Guid.NewGuid());
        var id1 = new SeasonId(leagueId, 2024);
        var id2 = new SeasonId(leagueId, 2024);

        Assert.That(id1.GetHashCode(), Is.EqualTo(id2.GetHashCode()));
    }
}
