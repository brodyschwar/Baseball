using PlayerService.Domain.ValueObjects;

namespace PlayerService.Tests.Domain.ValueObjects;

[TestFixture]
public class PlayerIdTests
{
    [Test]
    public void TestNew_ReturnsValidPlayerId()
    {
        var id = PlayerId.New();
        Assert.That(id.Value, Is.Not.EqualTo(Guid.Empty));
    }

    [Test]
    public void TestFromGuid_WhenGuidProvided_ReturnsPlayerIdWithCorrectValue()
    {
        var guid = Guid.NewGuid();
        var id = PlayerId.FromGuid(guid);
        Assert.That(id.Value, Is.EqualTo(guid));
    }

    [Test]
    public void TestEquality_WhenValuesAreEqual_ReturnsTrue()
    {
        var guid = Guid.NewGuid();
        var id1 = PlayerId.FromGuid(guid);
        var id2 = PlayerId.FromGuid(guid);
        
        Assert.That(id1, Is.EqualTo(id2));
        Assert.That(id1 == id2, Is.True);
    }
}
