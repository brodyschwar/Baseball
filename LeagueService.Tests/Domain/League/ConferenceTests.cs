using LeagueService.Domain;
using LeagueService.Domain.League;
using LeagueService.Domain.ValueObjects;

namespace LeagueServiceTests.Domain.LeagueAggregate;

[TestFixture]
public class ConferenceTests
{
    [Test]
    public void TestConstructor_WhenValid_SetsProperties()
    {
        var id = ConferenceId.New();

        var conference = new Conference(id, "American League", []);

        Assert.That(conference.Id, Is.EqualTo(id));
        Assert.That(conference.Name, Is.EqualTo("American League"));
        Assert.That(conference.Divisions, Is.Empty);
    }

    [Test]
    public void TestConstructor_TrimsName()
    {
        var conference = new Conference(ConferenceId.New(), "  American League  ", []);

        Assert.That(conference.Name, Is.EqualTo("American League"));
    }

    [Test]
    public void TestConstructor_WhenNameIsEmpty_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() =>
            new Conference(ConferenceId.New(), "", []));
    }

    [Test]
    public void TestConstructor_WhenNameIsWhitespace_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() =>
            new Conference(ConferenceId.New(), "   ", []));
    }

    [Test]
    public void TestAddDivision_AddsDivisionWithCorrectConferenceId()
    {
        var conferenceId = ConferenceId.New();
        var conference = new Conference(conferenceId, "American League", []);

        var division = conference.AddDivision(DivisionId.New(), "AL East");

        Assert.That(conference.Divisions, Has.Count.EqualTo(1));
        Assert.That(division.ConferenceId, Is.EqualTo(conferenceId));
        Assert.That(division.Name, Is.EqualTo("AL East"));
    }

    [Test]
    public void TestRename_UpdatesName()
    {
        var conference = new Conference(ConferenceId.New(), "American League", []);

        conference.Rename("AL");

        Assert.That(conference.Name, Is.EqualTo("AL"));
    }
}
