using SeasonService.Domain.ValueObjects;

namespace SeasonServiceTests.Domain.ValueObjects;

[TestFixture]
public class ScheduledGameIdTests
{
    [Test]
    public void TestNew_ReturnsNonEmptyGuid()
    {
        var id = ScheduledGameId.New();
        Assert.That(id.Value, Is.Not.EqualTo(Guid.Empty));
    }

    [Test]
    public void TestNew_TwoCalls_ReturnDifferentIds()
    {
        var id1 = ScheduledGameId.New();
        var id2 = ScheduledGameId.New();
        Assert.That(id1, Is.Not.EqualTo(id2));
    }

    [Test]
    public void TestFrom_PreservesGuid()
    {
        var guid = Guid.NewGuid();
        var id = ScheduledGameId.From(guid);
        Assert.That(id.Value, Is.EqualTo(guid));
    }

    [Test]
    public void TestEquality_WhenSameGuid_AreEqual()
    {
        var guid = Guid.NewGuid();
        var id1 = ScheduledGameId.From(guid);
        var id2 = ScheduledGameId.From(guid);

        Assert.That(id1, Is.EqualTo(id2));
        Assert.That(id1 == id2, Is.True);
    }

    [Test]
    public void TestEquality_WhenDifferentGuid_AreNotEqual()
    {
        var id1 = ScheduledGameId.New();
        var id2 = ScheduledGameId.New();
        Assert.That(id1, Is.Not.EqualTo(id2));
    }
}
