using TeamService.Domain.ValueObjects;

namespace TeamServiceTests.Domain.ValueObjects;

[TestFixture]
public class TeamIdTests
{
    [Test]
    public void TestNew_ReturnsNonEmptyGuid()
    {
        var id = TeamId.New();
        Assert.That(id.Value, Is.Not.EqualTo(Guid.Empty));
    }

    [Test]
    public void TestNew_EachCallReturnsDistinctId()
    {
        var id1 = TeamId.New();
        var id2 = TeamId.New();
        Assert.That(id1, Is.Not.EqualTo(id2));
    }

    [Test]
    public void TestFromGuid_WhenGuidProvided_ReturnsTeamIdWithCorrectValue()
    {
        var guid = Guid.NewGuid();
        var id = TeamId.FromGuid(guid);
        Assert.That(id.Value, Is.EqualTo(guid));
    }

    [Test]
    public void TestEquality_WhenValuesAreEqual_ReturnsTrue()
    {
        var guid = Guid.NewGuid();
        var id1 = TeamId.FromGuid(guid);
        var id2 = TeamId.FromGuid(guid);

        Assert.That(id1, Is.EqualTo(id2));
        Assert.That(id1 == id2, Is.True);
    }

    [Test]
    public void TestEquality_WhenValuesAreDifferent_ReturnsFalse()
    {
        var id1 = TeamId.New();
        var id2 = TeamId.New();
        Assert.That(id1, Is.Not.EqualTo(id2));
    }
}
