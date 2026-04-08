using TeamService.Domain;
using TeamService.Domain.Enums;
using TeamService.Domain.Team;
using TeamService.Domain.ValueObjects;

namespace TeamServiceTests.Domain.Team;

[TestFixture]
public class TeamIdentityPeriodTests
{
    [Test]
    public void TestConstructor_WhenValid_SetsProperties()
    {
        var id = TeamIdentityPeriodId.New();
        var from = new DateOnly(1969, 4, 8);

        var period = new TeamIdentityPeriod(id, "Montreal", "Expos", "MON", null, from, null);

        Assert.That(period.City, Is.EqualTo("Montreal"));
        Assert.That(period.Nickname, Is.EqualTo("Expos"));
        Assert.That(period.Abbreviation, Is.EqualTo("MON"));
        Assert.That(period.ChangeReason, Is.Null);
        Assert.That(period.EffectiveFrom, Is.EqualTo(from));
        Assert.That(period.EffectiveTo, Is.Null);
        Assert.That(period.IsOpen, Is.True);
    }

    [Test]
    public void TestConstructor_WhenCityIsNull_FullNameIsNicknameOnly()
    {
        var period = new TeamIdentityPeriod(
            TeamIdentityPeriodId.New(), null, "Athletics", "ATH", null,
            new DateOnly(1901, 1, 1), null);

        Assert.That(period.FullName, Is.EqualTo("Athletics"));
    }

    [Test]
    public void TestConstructor_WhenCityIsProvided_FullNameIncludesCity()
    {
        var period = new TeamIdentityPeriod(
            TeamIdentityPeriodId.New(), "Boston", "Red Sox", "BOS", null,
            new DateOnly(1901, 4, 26), null);

        Assert.That(period.FullName, Is.EqualTo("Boston Red Sox"));
    }

    [Test]
    public void TestConstructor_WhenNicknameIsEmpty_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() =>
            new TeamIdentityPeriod(TeamIdentityPeriodId.New(), "Boston", "", "BOS", null,
                new DateOnly(1901, 1, 1), null));
    }

    [Test]
    public void TestConstructor_WhenAbbreviationIsEmpty_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() =>
            new TeamIdentityPeriod(TeamIdentityPeriodId.New(), "Boston", "Red Sox", "", null,
                new DateOnly(1901, 1, 1), null));
    }

    [Test]
    public void TestConstructor_WhenAbbreviationExceedsMaxLength_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() =>
            new TeamIdentityPeriod(TeamIdentityPeriodId.New(), "Boston", "Red Sox", "BOST", null,
                new DateOnly(1901, 1, 1), null));
    }

    [Test]
    public void TestConstructor_WhenEffectiveToBeforeEffectiveFrom_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() =>
            new TeamIdentityPeriod(
                TeamIdentityPeriodId.New(), "Montreal", "Expos", "MON", null,
                new DateOnly(2005, 4, 4), new DateOnly(1969, 4, 8)));
    }

    [Test]
    public void TestConstructor_NormalizesAbbreviationToUpperCase()
    {
        var period = new TeamIdentityPeriod(
            TeamIdentityPeriodId.New(), "Boston", "Red Sox", "bos", null,
            new DateOnly(1901, 4, 26), null);

        Assert.That(period.Abbreviation, Is.EqualTo("BOS"));
    }

    [Test]
    public void TestContains_WhenDateIsInRange_ReturnsTrue()
    {
        var period = new TeamIdentityPeriod(
            TeamIdentityPeriodId.New(), "Montreal", "Expos", "MON", null,
            new DateOnly(1969, 4, 8), new DateOnly(2005, 4, 4));

        Assert.That(period.Contains(new DateOnly(1994, 4, 4)), Is.True);
        Assert.That(period.Contains(new DateOnly(1969, 4, 8)), Is.True);   // inclusive lower bound
    }

    [Test]
    public void TestContains_WhenDateIsExclusiveUpperBound_ReturnsFalse()
    {
        var period = new TeamIdentityPeriod(
            TeamIdentityPeriodId.New(), "Montreal", "Expos", "MON", null,
            new DateOnly(1969, 4, 8), new DateOnly(2005, 4, 4));

        // EffectiveTo is exclusive
        Assert.That(period.Contains(new DateOnly(2005, 4, 4)), Is.False);
    }

    [Test]
    public void TestContains_WhenOpenPeriodAndDateIsAfterStart_ReturnsTrue()
    {
        var period = new TeamIdentityPeriod(
            TeamIdentityPeriodId.New(), "Washington", "Nationals", "WSN", null,
            new DateOnly(2005, 4, 4), null);

        Assert.That(period.Contains(new DateOnly(2026, 4, 8)), Is.True);
    }

    [Test]
    public void TestContains_WhenDateIsBeforeEffectiveFrom_ReturnsFalse()
    {
        var period = new TeamIdentityPeriod(
            TeamIdentityPeriodId.New(), "Washington", "Nationals", "WSN", null,
            new DateOnly(2005, 4, 4), null);

        Assert.That(period.Contains(new DateOnly(1994, 4, 4)), Is.False);
    }

    [Test]
    public void TestClose_SetsEffectiveTo()
    {
        var period = new TeamIdentityPeriod(
            TeamIdentityPeriodId.New(), "Montreal", "Expos", "MON", null,
            new DateOnly(1969, 4, 8), null);

        period.Close(new DateOnly(2005, 4, 4));

        Assert.That(period.EffectiveTo, Is.EqualTo(new DateOnly(2005, 4, 4)));
        Assert.That(period.IsOpen, Is.False);
    }

    [Test]
    public void TestClose_WhenEffectiveToBeforeEffectiveFrom_ThrowsDomainException()
    {
        var period = new TeamIdentityPeriod(
            TeamIdentityPeriodId.New(), "Montreal", "Expos", "MON", null,
            new DateOnly(1969, 4, 8), null);

        Assert.Throws<DomainException>(() => period.Close(new DateOnly(1960, 1, 1)));
    }
}
