using TeamService.Domain;
using TeamService.Domain.Team;
using TeamService.Domain.ValueObjects;

namespace TeamServiceTests.Domain.Team;

[TestFixture]
public class TeamAliasTests
{
    [Test]
    public void TestConstructor_WhenValid_SetsProperties()
    {
        var id = TeamAliasId.New();
        var alias = new TeamAlias(id, "Boston Red Sox", "manual", isPrimary: true);

        Assert.That(alias.Value, Is.EqualTo("Boston Red Sox"));
        Assert.That(alias.NormalizedValue, Is.EqualTo("boston red sox"));
        Assert.That(alias.Source, Is.EqualTo("manual"));
        Assert.That(alias.IsPrimary, Is.True);
    }

    [Test]
    public void TestConstructor_WhenValueIsEmpty_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() =>
            new TeamAlias(TeamAliasId.New(), "", null, isPrimary: false));
    }

    [Test]
    public void TestConstructor_WhenValueIsOnlyPunctuation_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() =>
            new TeamAlias(TeamAliasId.New(), "---", null, isPrimary: false));
    }

    [Test]
    public void TestConstructor_WhenValueExceedsMaxLength_ThrowsDomainException()
    {
        var tooLong = new string('A', TeamAlias.MaxLength + 1);
        Assert.Throws<DomainException>(() =>
            new TeamAlias(TeamAliasId.New(), tooLong, null, isPrimary: false));
    }

    [Test]
    public void TestConstructor_NormalizesAccentedCharacters()
    {
        var alias = new TeamAlias(TeamAliasId.New(), "Montréal Expos", null, isPrimary: false);
        Assert.That(alias.NormalizedValue, Is.EqualTo("montreal expos"));
    }

    [Test]
    public void TestPromote_SetsIsPrimaryToTrue()
    {
        var alias = new TeamAlias(TeamAliasId.New(), "Expos", null, isPrimary: false);
        alias.Promote();
        Assert.That(alias.IsPrimary, Is.True);
    }

    [Test]
    public void TestDemote_SetsIsPrimaryToFalse()
    {
        var alias = new TeamAlias(TeamAliasId.New(), "Boston Red Sox", null, isPrimary: true);
        alias.Demote();
        Assert.That(alias.IsPrimary, Is.False);
    }
}
