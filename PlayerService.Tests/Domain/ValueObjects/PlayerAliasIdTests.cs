using PlayerService.Domain.ValueObjects;

namespace PlayerService.Tests.Domain.ValueObjects;

[TestFixture]
public class PlayerAliasIdTests
{
    [Test]
    public void TestNew_ReturnsValidPlayerAliasId()
    {
        var id = PlayerAliasId.New();
        Assert.That(id.Value, Is.Not.EqualTo(Guid.Empty));
    }

    [Test]
    public void TestFromGuid_WhenGuidProvided_ReturnsPlayerAliasIdWithCorrectValue()
    {
        var guid = Guid.NewGuid();
        var id = PlayerAliasId.FromGuid(guid);
        Assert.That(id.Value, Is.EqualTo(guid));
    }
}
