using PlayerService.Domain;
using PlayerService.Domain.Enums;
using PlayerService.Domain.ValueObjects;

namespace PlayerService.Tests.Domain.ValueObjects;

[TestFixture]
public class PlayerExternalIdTests
{
    [Test]
    public void TestConstructor_WhenValidInput_DoesNotThrow()
    {
        Assert.DoesNotThrow(() => new PlayerExternalId(PlayerExternalIdSource.MlbStatsApi, "123456"));
    }

    [Test]
    public void TestConstructor_WhenValueIsEmpty_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() => new PlayerExternalId(PlayerExternalIdSource.MlbStatsApi, ""));
    }

    [Test]
    public void TestConstructor_WhenValueIsTooLong_ThrowsDomainException()
    {
        var longValue = new string('a', PlayerExternalId.MaxLength + 1);
        Assert.Throws<DomainException>(() => new PlayerExternalId(PlayerExternalIdSource.MlbStatsApi, longValue));
    }

    [Test]
    public void TestEquality_WhenSourceAndValueAreEqual_ReturnsTrue()
    {
        var id1 = new PlayerExternalId(PlayerExternalIdSource.MlbStatsApi, "123");
        var id2 = new PlayerExternalId(PlayerExternalIdSource.MlbStatsApi, "123");
        
        Assert.That(id1, Is.EqualTo(id2));
    }
}
