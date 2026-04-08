using TeamService.Domain;
using TeamService.Domain.Enums;
using TeamService.Domain.ValueObjects;

namespace TeamServiceTests.Domain.ValueObjects;

[TestFixture]
public class TeamExternalIdTests
{
    [Test]
    public void TestConstructor_WhenValid_SetsProperties()
    {
        var id = new TeamExternalId(TeamExternalIdSource.MlbStatsApi, "137");

        Assert.That(id.Source, Is.EqualTo(TeamExternalIdSource.MlbStatsApi));
        Assert.That(id.Value, Is.EqualTo("137"));
    }

    [Test]
    public void TestConstructor_WhenValueIsEmpty_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() => new TeamExternalId(TeamExternalIdSource.MlbStatsApi, ""));
    }

    [Test]
    public void TestConstructor_WhenValueIsWhitespace_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() => new TeamExternalId(TeamExternalIdSource.Retrosheet, "   "));
    }

    [Test]
    public void TestConstructor_WhenValueExceedsMaxLength_ThrowsDomainException()
    {
        var tooLong = new string('X', TeamExternalId.MaxLength + 1);
        Assert.Throws<DomainException>(() => new TeamExternalId(TeamExternalIdSource.RetroId, tooLong));
    }

    [Test]
    public void TestConstructor_TrimsWhitespaceFromValue()
    {
        var id = new TeamExternalId(TeamExternalIdSource.Retrosheet, "  MON  ");
        Assert.That(id.Value, Is.EqualTo("MON"));
    }
}
