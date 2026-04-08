using PlayerService.Domain;
using PlayerService.Domain.Player;
using PlayerService.Domain.ValueObjects;

namespace PlayerService.Tests.Domain.Player;

[TestFixture]
public class PlayerAliasTests
{
    [Test]
    public void TestConstructor_WhenValidInput_SetsProperties()
    {
        var id = PlayerAliasId.New();
        var alias = new PlayerAlias(id, "Sho-time", "manual", false);

        Assert.That(alias.Id, Is.EqualTo(id));
        Assert.That(alias.Value, Is.EqualTo("Sho-time"));
        Assert.That(alias.Source, Is.EqualTo("manual"));
        Assert.That(alias.IsPrimary, Is.False);
        Assert.That(alias.NormalizedValue, Is.EqualTo("shotime"));
    }

    [Test]
    public void TestConstructor_WhenValueIsEmpty_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() => new PlayerAlias(PlayerAliasId.New(), "", null, false));
    }

    [Test]
    public void TestConstructor_WhenValueContainsNoAlphanumeric_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() => new PlayerAlias(PlayerAliasId.New(), "!!!", null, false));
    }

    [Test]
    public void TestPromote_WhenCalled_SetsIsPrimaryToTrue()
    {
        var alias = new PlayerAlias(PlayerAliasId.New(), "Sho-time", null, false);
        alias.Promote();
        Assert.That(alias.IsPrimary, Is.True);
    }

    [Test]
    public void TestDemote_WhenCalled_SetsIsPrimaryToFalse()
    {
        var alias = new PlayerAlias(PlayerAliasId.New(), "Sho-time", null, true);
        alias.Demote();
        Assert.That(alias.IsPrimary, Is.False);
    }
}
