using LeagueService.Domain.ValueObjects;

namespace LeagueServiceTests.Domain.ValueObjects;

[TestFixture]
public class LeagueIdTests
{
    [Test]
    public void TestNew_GeneratesUniqueIds()
    {
        var a = LeagueId.New();
        var b = LeagueId.New();

        Assert.That(a, Is.Not.EqualTo(b));
    }

    [Test]
    public void TestFromGuid_RoundTrips()
    {
        var guid = Guid.NewGuid();
        var id = LeagueId.FromGuid(guid);

        Assert.That(id.Value, Is.EqualTo(guid));
    }

    [Test]
    public void TestEquality_SameGuid_AreEqual()
    {
        var guid = Guid.NewGuid();
        var a = LeagueId.FromGuid(guid);
        var b = LeagueId.FromGuid(guid);

        Assert.That(a, Is.EqualTo(b));
    }
}
