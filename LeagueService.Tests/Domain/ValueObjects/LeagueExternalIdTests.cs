using LeagueService.Domain;
using LeagueService.Domain.Enums;
using LeagueService.Domain.ValueObjects;

namespace LeagueServiceTests.Domain.ValueObjects;

[TestFixture]
public class LeagueExternalIdTests
{
    [Test]
    public void TestConstructor_WhenValid_CreatesInstance()
    {
        var externalId = new LeagueExternalId(LeagueExternalIdSource.MlbStatsApi, "ML");

        Assert.That(externalId.Source, Is.EqualTo(LeagueExternalIdSource.MlbStatsApi));
        Assert.That(externalId.Value, Is.EqualTo("ML"));
    }

    [Test]
    public void TestConstructor_TrimsWhitespace()
    {
        var externalId = new LeagueExternalId(LeagueExternalIdSource.Retrosheet, "  RS  ");

        Assert.That(externalId.Value, Is.EqualTo("RS"));
    }

    [Test]
    public void TestConstructor_WhenValueIsEmpty_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() => new LeagueExternalId(LeagueExternalIdSource.MlbStatsApi, ""));
    }

    [Test]
    public void TestConstructor_WhenValueIsWhitespace_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() => new LeagueExternalId(LeagueExternalIdSource.MlbStatsApi, "   "));
    }

    [Test]
    public void TestConstructor_WhenValueExceedsMaxLength_ThrowsDomainException()
    {
        var tooLong = new string('x', LeagueExternalId.MaxLength + 1);
        Assert.Throws<DomainException>(() => new LeagueExternalId(LeagueExternalIdSource.MlbStatsApi, tooLong));
    }

    [Test]
    public void TestEquality_SameSourceAndValue_AreEqual()
    {
        var a = new LeagueExternalId(LeagueExternalIdSource.MlbStatsApi, "ML");
        var b = new LeagueExternalId(LeagueExternalIdSource.MlbStatsApi, "ML");

        Assert.That(a, Is.EqualTo(b));
    }

    [Test]
    public void TestEquality_DifferentSource_AreNotEqual()
    {
        var a = new LeagueExternalId(LeagueExternalIdSource.MlbStatsApi, "ML");
        var b = new LeagueExternalId(LeagueExternalIdSource.Retrosheet, "ML");

        Assert.That(a, Is.Not.EqualTo(b));
    }

    [Test]
    public void TestEquality_DifferentValue_AreNotEqual()
    {
        var a = new LeagueExternalId(LeagueExternalIdSource.MlbStatsApi, "ML");
        var b = new LeagueExternalId(LeagueExternalIdSource.MlbStatsApi, "MLB");

        Assert.That(a, Is.Not.EqualTo(b));
    }
}
