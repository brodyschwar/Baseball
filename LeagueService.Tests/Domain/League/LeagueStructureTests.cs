using LeagueService.Domain;
using LeagueService.Domain.League;
using LeagueService.Domain.ValueObjects;

namespace LeagueServiceTests.Domain.LeagueAggregate;

[TestFixture]
public class LeagueStructureTests
{
    private static LeagueStructure MakeStructure(
        DateOnly? effectiveFrom = null,
        DateOnly? effectiveTo = null)
    {
        return new LeagueStructure(
            LeagueStructureId.New(),
            effectiveFrom ?? new DateOnly(1969, 1, 1),
            effectiveTo,
            []);
    }

    [Test]
    public void TestConstructor_WhenValid_SetsProperties()
    {
        var id = LeagueStructureId.New();
        var from = new DateOnly(1969, 1, 1);

        var structure = new LeagueStructure(id, from, null, []);

        Assert.That(structure.Id, Is.EqualTo(id));
        Assert.That(structure.EffectiveFrom, Is.EqualTo(from));
        Assert.That(structure.EffectiveTo, Is.Null);
        Assert.That(structure.IsActive, Is.True);
        Assert.That(structure.Conferences, Is.Empty);
    }

    [Test]
    public void TestConstructor_WhenEffectiveToIsBeforeEffectiveFrom_ThrowsDomainException()
    {
        var from = new DateOnly(1969, 1, 1);
        var to = new DateOnly(1968, 12, 31);

        Assert.Throws<DomainException>(() =>
            new LeagueStructure(LeagueStructureId.New(), from, to, []));
    }

    [Test]
    public void TestConstructor_WhenEffectiveToEqualsEffectiveFrom_ThrowsDomainException()
    {
        var date = new DateOnly(1969, 1, 1);

        Assert.Throws<DomainException>(() =>
            new LeagueStructure(LeagueStructureId.New(), date, date, []));
    }

    [Test]
    public void TestIsActive_WhenEffectiveToIsNull_ReturnsTrue()
    {
        Assert.That(MakeStructure().IsActive, Is.True);
    }

    [Test]
    public void TestIsActive_WhenEffectiveToIsSet_ReturnsFalse()
    {
        Assert.That(MakeStructure(effectiveTo: new DateOnly(1994, 1, 1)).IsActive, Is.False);
    }

    [Test]
    public void TestWasActiveOn_WhenDateIsWithinLifespan_ReturnsTrue()
    {
        var structure = MakeStructure(
            effectiveFrom: new DateOnly(1969, 1, 1),
            effectiveTo: new DateOnly(1994, 1, 1));

        Assert.That(structure.WasActiveOn(new DateOnly(1980, 6, 15)), Is.True);
    }

    [Test]
    public void TestWasActiveOn_WhenDateIsOnEffectiveFrom_ReturnsTrue()
    {
        var structure = MakeStructure(effectiveFrom: new DateOnly(1969, 1, 1));

        Assert.That(structure.WasActiveOn(new DateOnly(1969, 1, 1)), Is.True);
    }

    [Test]
    public void TestWasActiveOn_WhenDateIsOnEffectiveTo_ReturnsFalse()
    {
        // EffectiveTo is exclusive
        var structure = MakeStructure(
            effectiveFrom: new DateOnly(1969, 1, 1),
            effectiveTo: new DateOnly(1994, 1, 1));

        Assert.That(structure.WasActiveOn(new DateOnly(1994, 1, 1)), Is.False);
    }

    [Test]
    public void TestWasActiveOn_WhenDateIsBeforeEffectiveFrom_ReturnsFalse()
    {
        var structure = MakeStructure(effectiveFrom: new DateOnly(1969, 1, 1));

        Assert.That(structure.WasActiveOn(new DateOnly(1968, 12, 31)), Is.False);
    }

    [Test]
    public void TestWasActiveOn_WhenOpenAndFutureDate_ReturnsTrue()
    {
        var structure = MakeStructure(effectiveFrom: new DateOnly(1969, 1, 1));

        Assert.That(structure.WasActiveOn(new DateOnly(2099, 1, 1)), Is.True);
    }

    [Test]
    public void TestAddConference_AddsConferenceToCollection()
    {
        var structure = MakeStructure();
        var id = ConferenceId.New();

        var conference = structure.AddConference(id, "American League");

        Assert.That(structure.Conferences, Has.Count.EqualTo(1));
        Assert.That(conference.Name, Is.EqualTo("American League"));
        Assert.That(conference.Id, Is.EqualTo(id));
    }

    [Test]
    public void TestGetConference_WhenExists_ReturnsConference()
    {
        var structure = MakeStructure();
        var id = ConferenceId.New();
        structure.AddConference(id, "American League");

        var found = structure.GetConference(id);

        Assert.That(found, Is.Not.Null);
        Assert.That(found!.Id, Is.EqualTo(id));
    }

    [Test]
    public void TestGetConference_WhenNotExists_ReturnsNull()
    {
        var structure = MakeStructure();

        var found = structure.GetConference(ConferenceId.New());

        Assert.That(found, Is.Null);
    }

    [Test]
    public void TestDeactivate_SetsEffectiveTo()
    {
        var structure = MakeStructure();
        var effectiveTo = new DateOnly(1994, 1, 1);

        structure.Deactivate(effectiveTo);

        Assert.That(structure.EffectiveTo, Is.EqualTo(effectiveTo));
        Assert.That(structure.IsActive, Is.False);
    }
}
