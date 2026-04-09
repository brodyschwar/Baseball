using LeagueService.Domain.ValueObjects;

namespace LeagueServiceTests.Domain.ValueObjects;

[TestFixture]
public class LeagueStructureIdTests
{
    [Test]
    public void TestNew_GeneratesUniqueIds()
    {
        var a = LeagueStructureId.New();
        var b = LeagueStructureId.New();

        Assert.That(a, Is.Not.EqualTo(b));
    }

    [Test]
    public void TestFromGuid_RoundTrips()
    {
        var guid = Guid.NewGuid();
        var id = LeagueStructureId.FromGuid(guid);

        Assert.That(id.Value, Is.EqualTo(guid));
    }

    [Test]
    public void TestEquality_SameGuid_AreEqual()
    {
        var guid = Guid.NewGuid();
        var a = LeagueStructureId.FromGuid(guid);
        var b = LeagueStructureId.FromGuid(guid);

        Assert.That(a, Is.EqualTo(b));
    }
}
