using SeasonService.Domain;
using SeasonService.Domain.Events;
using SeasonService.Domain.Season;
using SeasonService.Domain.ValueObjects;
using SeasonServiceTests.Builders;

namespace SeasonServiceTests.Domain.Season;

[TestFixture]
public class SeasonTests
{
    // ── Season.Create ─────────────────────────────────────────────────────────

    [Test]
    public void TestCreate_WhenValid_ReturnsSeasonAndRaisesEvent()
    {
        var leagueId = SeasonBuilder.DefaultLeagueId;
        var result = SeasonService.Domain.Season.Season.Create(leagueId, 2024);

        Assert.That(result.IsError, Is.False);
        var season = result.Value;
        Assert.That(season.LeagueId, Is.EqualTo(leagueId));
        Assert.That(season.Year, Is.EqualTo(2024));
        Assert.That(season.TeamSeasons, Is.Empty);
        Assert.That(season.Id, Is.EqualTo(new SeasonId(leagueId, 2024)));
        Assert.That(season.DomainEvents, Has.Some.InstanceOf<SeasonCreated>());
    }

    [Test]
    public void TestCreate_WhenYearIsMinimumBoundary_Succeeds()
    {
        var result = SeasonService.Domain.Season.Season.Create(SeasonBuilder.DefaultLeagueId, 1800);
        Assert.That(result.IsError, Is.False);
        Assert.That(result.Value.Year, Is.EqualTo(1800));
    }

    [Test]
    public void TestCreate_WhenYearTooEarly_ReturnsValidationError()
    {
        var result = SeasonService.Domain.Season.Season.Create(SeasonBuilder.DefaultLeagueId, 1799);

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("Season.YearTooEarly"));
    }

    [TestCase(0)]
    [TestCase(-1)]
    [TestCase(1000)]
    public void TestCreate_WhenYearBelowMinimum_ReturnsValidationError(int year)
    {
        var result = SeasonService.Domain.Season.Season.Create(SeasonBuilder.DefaultLeagueId, year);
        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("Season.YearTooEarly"));
    }

    [Test]
    public void TestCreate_SeasonCreatedEvent_CarriesCorrectPayload()
    {
        var leagueId = SeasonBuilder.DefaultLeagueId;
        var season = SeasonService.Domain.Season.Season.Create(leagueId, 2024).Value;

        var evt = season.DomainEvents.OfType<SeasonCreated>().Single();
        Assert.That(evt.SeasonId, Is.EqualTo(new SeasonId(leagueId, 2024)));
        Assert.That(evt.LeagueId, Is.EqualTo(leagueId));
        Assert.That(evt.Year, Is.EqualTo(2024));
        Assert.That(evt.OccurredAt, Is.Not.EqualTo(default(DateTimeOffset)));
    }

    // ── Rehydrate ─────────────────────────────────────────────────────────────

    [Test]
    public void TestRehydrate_DoesNotRaiseDomainEvents()
    {
        var id = new SeasonId(SeasonBuilder.DefaultLeagueId, 2024);
        var season = SeasonService.Domain.Season.Season.Rehydrate(id, []);

        Assert.That(season.DomainEvents, Is.Empty);
        Assert.That(season.Id, Is.EqualTo(id));
    }

    // ── AddTeam ───────────────────────────────────────────────────────────────

    [Test]
    public void TestAddTeam_WhenValid_AddsTeamAndRaisesEvent()
    {
        var season = SeasonBuilder.Empty();
        season.ClearDomainEvents();

        var result = season.AddTeam(
            SeasonBuilder.DefaultHomeTeamId,
            SeasonBuilder.DefaultDivisionId,
            SeasonBuilder.DefaultConferenceId);

        Assert.That(result.IsError, Is.False);
        Assert.That(season.TeamSeasons, Has.Exactly(1).Items);
        Assert.That(season.ContainsTeam(SeasonBuilder.DefaultHomeTeamId), Is.True);
        Assert.That(season.DomainEvents, Has.Some.InstanceOf<TeamAddedToSeason>());
    }

    [Test]
    public void TestAddTeam_TeamAddedEvent_CarriesCorrectPayload()
    {
        var season = SeasonBuilder.Empty();
        season.ClearDomainEvents();
        season.AddTeam(SeasonBuilder.DefaultHomeTeamId, SeasonBuilder.DefaultDivisionId, SeasonBuilder.DefaultConferenceId);

        var evt = season.DomainEvents.OfType<TeamAddedToSeason>().Single();
        Assert.That(evt.SeasonId, Is.EqualTo(season.Id));
        Assert.That(evt.TeamId, Is.EqualTo(SeasonBuilder.DefaultHomeTeamId));
        Assert.That(evt.DivisionId, Is.EqualTo(SeasonBuilder.DefaultDivisionId));
        Assert.That(evt.ConferenceId, Is.EqualTo(SeasonBuilder.DefaultConferenceId));
    }

    [Test]
    public void TestAddTeam_WhenTeamAlreadyInSeason_ReturnsConflict()
    {
        var season = SeasonBuilder.Empty();
        season.AddTeam(SeasonBuilder.DefaultHomeTeamId, SeasonBuilder.DefaultDivisionId, SeasonBuilder.DefaultConferenceId);
        season.ClearDomainEvents();

        var result = season.AddTeam(SeasonBuilder.DefaultHomeTeamId, SeasonBuilder.DefaultDivisionId, SeasonBuilder.DefaultConferenceId);

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Type, Is.EqualTo(ErrorOr.ErrorType.Conflict));
        Assert.That(result.FirstError.Code, Is.EqualTo("Season.TeamAlreadyInSeason"));
        Assert.That(season.DomainEvents, Is.Empty);
    }

    [Test]
    public void TestAddTeam_MultipleDifferentTeams_AllEnrolled()
    {
        var season = SeasonBuilder.Empty();
        var teamIds = Enumerable.Range(0, 5)
            .Select(_ => TeamId.From(Guid.NewGuid()))
            .ToList();

        foreach (var id in teamIds)
        {
            var r = season.AddTeam(id, SeasonBuilder.DefaultDivisionId, SeasonBuilder.DefaultConferenceId);
            Assert.That(r.IsError, Is.False);
        }

        Assert.That(season.TeamSeasons, Has.Exactly(5).Items);
        foreach (var id in teamIds)
            Assert.That(season.ContainsTeam(id), Is.True);
    }

    // ── RemoveTeam ────────────────────────────────────────────────────────────

    [Test]
    public void TestRemoveTeam_WhenPresent_RemovesTeamAndRaisesEvent()
    {
        var season = SeasonBuilder.Empty();
        season.AddTeam(SeasonBuilder.DefaultHomeTeamId, SeasonBuilder.DefaultDivisionId, SeasonBuilder.DefaultConferenceId);
        season.ClearDomainEvents();

        var result = season.RemoveTeam(SeasonBuilder.DefaultHomeTeamId);

        Assert.That(result.IsError, Is.False);
        Assert.That(season.TeamSeasons, Is.Empty);
        Assert.That(season.ContainsTeam(SeasonBuilder.DefaultHomeTeamId), Is.False);
        Assert.That(season.DomainEvents, Has.Some.InstanceOf<TeamRemovedFromSeason>());
    }

    [Test]
    public void TestRemoveTeam_Event_CarriesCorrectPayload()
    {
        var season = SeasonBuilder.Empty();
        season.AddTeam(SeasonBuilder.DefaultHomeTeamId, SeasonBuilder.DefaultDivisionId, SeasonBuilder.DefaultConferenceId);
        season.ClearDomainEvents();
        season.RemoveTeam(SeasonBuilder.DefaultHomeTeamId);

        var evt = season.DomainEvents.OfType<TeamRemovedFromSeason>().Single();
        Assert.That(evt.SeasonId, Is.EqualTo(season.Id));
        Assert.That(evt.TeamId, Is.EqualTo(SeasonBuilder.DefaultHomeTeamId));
    }

    [Test]
    public void TestRemoveTeam_WhenNotPresent_ReturnsNotFound()
    {
        var season = SeasonBuilder.Empty();

        var result = season.RemoveTeam(SeasonBuilder.DefaultHomeTeamId);

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Type, Is.EqualTo(ErrorOr.ErrorType.NotFound));
        Assert.That(result.FirstError.Code, Is.EqualTo("Season.TeamNotInSeason"));
    }

    // ── ContainsTeam / FindTeamSeason ─────────────────────────────────────────

    [Test]
    public void TestContainsTeam_WhenEnrolled_ReturnsTrue()
    {
        var season = SeasonBuilder.WithTwoTeams();
        Assert.That(season.ContainsTeam(SeasonBuilder.DefaultHomeTeamId), Is.True);
        Assert.That(season.ContainsTeam(SeasonBuilder.DefaultAwayTeamId), Is.True);
    }

    [Test]
    public void TestContainsTeam_WhenNotEnrolled_ReturnsFalse()
    {
        var season = SeasonBuilder.Empty();
        Assert.That(season.ContainsTeam(TeamId.From(Guid.NewGuid())), Is.False);
    }

    [Test]
    public void TestFindTeamSeason_WhenEnrolled_ReturnsTeamSeason()
    {
        var season = SeasonBuilder.WithTwoTeams();
        var ts = season.FindTeamSeason(SeasonBuilder.DefaultHomeTeamId);

        Assert.That(ts, Is.Not.Null);
        Assert.That(ts!.TeamId, Is.EqualTo(SeasonBuilder.DefaultHomeTeamId));
        Assert.That(ts.DivisionId, Is.EqualTo(SeasonBuilder.DefaultDivisionId));
        Assert.That(ts.ConferenceId, Is.EqualTo(SeasonBuilder.DefaultConferenceId));
        Assert.That(ts.SeasonId, Is.EqualTo(season.Id));
    }

    [Test]
    public void TestFindTeamSeason_WhenNotEnrolled_ReturnsNull()
    {
        var season = SeasonBuilder.Empty();
        Assert.That(season.FindTeamSeason(TeamId.From(Guid.NewGuid())), Is.Null);
    }

    // ── TeamSeason child entity ───────────────────────────────────────────────

    [Test]
    public void TestTeamSeason_IdDerivesTeamIdAndSeasonId()
    {
        var season = SeasonBuilder.Empty();
        season.AddTeam(SeasonBuilder.DefaultHomeTeamId, SeasonBuilder.DefaultDivisionId, SeasonBuilder.DefaultConferenceId);

        var ts = season.FindTeamSeason(SeasonBuilder.DefaultHomeTeamId)!;
        Assert.That(ts.Id, Is.EqualTo(new TeamSeasonId(SeasonBuilder.DefaultHomeTeamId, season.Id)));
        Assert.That(ts.TeamId, Is.EqualTo(SeasonBuilder.DefaultHomeTeamId));
        Assert.That(ts.SeasonId, Is.EqualTo(season.Id));
    }
}
