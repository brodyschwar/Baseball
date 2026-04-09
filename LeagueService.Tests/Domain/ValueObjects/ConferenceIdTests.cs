using LeagueService.Domain.ValueObjects;

namespace LeagueServiceTests.Domain.ValueObjects;

[TestFixture]
public class ConferenceIdTests
{
    [Test]
    public void TestNew_GeneratesUniqueIds()
    {
        var a = ConferenceId.New();
        var b = ConferenceId.New();

        Assert.That(a, Is.Not.EqualTo(b));
    }

    [Test]
    public void TestFromGuid_RoundTrips()
    {
        var guid = Guid.NewGuid();
        var id = ConferenceId.FromGuid(guid);

        Assert.That(id.Value, Is.EqualTo(guid));
    }

    [Test]
    public void TestEquality_SameGuid_AreEqual()
    {
        var guid = Guid.NewGuid();
        var a = ConferenceId.FromGuid(guid);
        var b = ConferenceId.FromGuid(guid);

        Assert.That(a, Is.EqualTo(b));
    }
}
