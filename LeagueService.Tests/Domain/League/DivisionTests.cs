using LeagueService.Domain;
using LeagueService.Domain.League;
using LeagueService.Domain.ValueObjects;

namespace LeagueServiceTests.Domain.LeagueAggregate;

[TestFixture]
public class DivisionTests
{
    [Test]
    public void TestConstructor_WhenValid_SetsProperties()
    {
        var id = DivisionId.New();
        var conferenceId = ConferenceId.New();

        var division = new Division(id, conferenceId, "AL East");

        Assert.That(division.Id, Is.EqualTo(id));
        Assert.That(division.ConferenceId, Is.EqualTo(conferenceId));
        Assert.That(division.Name, Is.EqualTo("AL East"));
    }

    [Test]
    public void TestConstructor_TrimsName()
    {
        var division = new Division(DivisionId.New(), ConferenceId.New(), "  AL East  ");

        Assert.That(division.Name, Is.EqualTo("AL East"));
    }

    [Test]
    public void TestConstructor_WhenNameIsEmpty_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() =>
            new Division(DivisionId.New(), ConferenceId.New(), ""));
    }

    [Test]
    public void TestConstructor_WhenNameIsWhitespace_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() =>
            new Division(DivisionId.New(), ConferenceId.New(), "   "));
    }

    [Test]
    public void TestRename_UpdatesName()
    {
        var division = new Division(DivisionId.New(), ConferenceId.New(), "AL East");

        division.Rename("AL East Renamed");

        Assert.That(division.Name, Is.EqualTo("AL East Renamed"));
    }
}
