using LeagueService.Domain.ValueObjects;

namespace LeagueServiceTests.Domain.ValueObjects;

[TestFixture]
public class DivisionIdTests
{
    [Test]
    public void TestNew_GeneratesUniqueIds()
    {
        var a = DivisionId.New();
        var b = DivisionId.New();

        Assert.That(a, Is.Not.EqualTo(b));
    }

    [Test]
    public void TestFromGuid_RoundTrips()
    {
        var guid = Guid.NewGuid();
        var id = DivisionId.FromGuid(guid);

        Assert.That(id.Value, Is.EqualTo(guid));
    }

    [Test]
    public void TestEquality_SameGuid_AreEqual()
    {
        var guid = Guid.NewGuid();
        var a = DivisionId.FromGuid(guid);
        var b = DivisionId.FromGuid(guid);

        Assert.That(a, Is.EqualTo(b));
    }
}
