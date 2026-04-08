using PlayerService.Domain.ValueObjects;

namespace PlayerService.Tests.Domain.ValueObjects;

[TestFixture]
public class PlayerStatusPeriodIdTests
{
    [Test]
    public void TestNew_ReturnsValidPlayerStatusPeriodId()
    {
        var id = PlayerStatusPeriodId.New();
        Assert.That(id.Value, Is.Not.EqualTo(Guid.Empty));
    }

    [Test]
    public void TestFromGuid_WhenGuidProvided_ReturnsPlayerStatusPeriodIdWithCorrectValue()
    {
        var guid = Guid.NewGuid();
        var id = PlayerStatusPeriodId.FromGuid(guid);
        Assert.That(id.Value, Is.EqualTo(guid));
    }
}
