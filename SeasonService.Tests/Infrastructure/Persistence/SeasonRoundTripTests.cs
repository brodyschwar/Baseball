using SeasonService.Domain.Season;
using SeasonService.Domain.ValueObjects;
using SeasonService.Infrastructure.Persistence.Mappers;
using SeasonService.Infrastructure.Persistence.PersistenceModels;
using SeasonServiceTests.Builders;

namespace SeasonServiceTests.Infrastructure.Persistence;

[TestFixture]
public class SeasonRoundTripTests
{
    private SeasonMapper _mapper = null!;
    private SeasonRehydrator _rehydrator = null!;

    [SetUp]
    public void SetUp()
    {
        _mapper     = new SeasonMapper();
        _rehydrator = new SeasonRehydrator();
    }

    // ── Mapper tests ──────────────────────────────────────────────────────────

    [Test]
    public void Map_EmptySeason_SetsLeagueIdAndYear()
    {
        var season = SeasonBuilder.Empty(2024);
        var model = new SeasonPersistenceModel();

        var result = _mapper.Map(season, model);

        Assert.That(result.IsError, Is.False);
        Assert.That(model.LeagueId, Is.EqualTo(SeasonBuilder.DefaultLeagueId.Value));
        Assert.That(model.Year, Is.EqualTo(2024));
        Assert.That(model.TeamSeasons, Is.Empty);
    }

    [Test]
    public void Map_SeasonWithTeams_PopulatesTeamSeasonCollection()
    {
        var season = SeasonBuilder.WithTwoTeams(2024);
        var model = new SeasonPersistenceModel();

        _mapper.Map(season, model);

        Assert.That(model.TeamSeasons, Has.Count.EqualTo(2));
    }

    [Test]
    public void Map_TeamSeason_HasCorrectDivisionAndConference()
    {
        var season = SeasonBuilder.Empty(2024);
        season.AddTeam(SeasonBuilder.DefaultHomeTeamId, SeasonBuilder.DefaultDivisionId,
            SeasonBuilder.DefaultConferenceId);
        var model = new SeasonPersistenceModel();

        _mapper.Map(season, model);

        var ts = model.TeamSeasons.Single();
        Assert.That(ts.TeamId, Is.EqualTo(SeasonBuilder.DefaultHomeTeamId.Value));
        Assert.That(ts.DivisionId, Is.EqualTo(SeasonBuilder.DefaultDivisionId.Value));
        Assert.That(ts.ConferenceId, Is.EqualTo(SeasonBuilder.DefaultConferenceId.Value));
        Assert.That(ts.LeagueId, Is.EqualTo(SeasonBuilder.DefaultLeagueId.Value));
        Assert.That(ts.Year, Is.EqualTo(2024));
    }

    [Test]
    public void Map_RemoveTeam_ReconcilesDropsRowFromCollection()
    {
        var season = SeasonBuilder.WithTwoTeams(2024);
        var model = new SeasonPersistenceModel();
        _mapper.Map(season, model); // initial state: 2 rows

        // Remove one team and re-map into the same model instance.
        season.RemoveTeam(SeasonBuilder.DefaultHomeTeamId);
        _mapper.Map(season, model);

        Assert.That(model.TeamSeasons, Has.Count.EqualTo(1));
        Assert.That(model.TeamSeasons[0].TeamId, Is.EqualTo(SeasonBuilder.DefaultAwayTeamId.Value));
    }

    [Test]
    public void Map_AddTeamTwice_ReconcileDoesNotDuplicate()
    {
        var season = SeasonBuilder.Empty(2024);
        season.AddTeam(SeasonBuilder.DefaultHomeTeamId, SeasonBuilder.DefaultDivisionId,
            SeasonBuilder.DefaultConferenceId);
        var model = new SeasonPersistenceModel();
        _mapper.Map(season, model); // first sync

        // Re-map with no changes to the domain aggregate.
        _mapper.Map(season, model);

        Assert.That(model.TeamSeasons, Has.Count.EqualTo(1));
    }

    // ── Rehydrator tests ──────────────────────────────────────────────────────

    [Test]
    public void Rehydrate_EmptySeason_ReturnsSeasonWithCorrectId()
    {
        var model = new SeasonPersistenceModel
        {
            LeagueId    = SeasonBuilder.DefaultLeagueId.Value,
            Year        = 2024,
            TeamSeasons = []
        };

        var result = _rehydrator.Rehydrate(model);

        Assert.That(result.IsError, Is.False);
        Assert.That(result.Value.LeagueId, Is.EqualTo(SeasonBuilder.DefaultLeagueId));
        Assert.That(result.Value.Year, Is.EqualTo(2024));
        Assert.That(result.Value.TeamSeasons, Is.Empty);
    }

    [Test]
    public void Rehydrate_SeasonWithTeam_ReturnsCorrectTeamSeason()
    {
        var model = new SeasonPersistenceModel
        {
            LeagueId = SeasonBuilder.DefaultLeagueId.Value,
            Year     = 2024,
            TeamSeasons =
            [
                new TeamSeasonPersistenceModel
                {
                    TeamId      = SeasonBuilder.DefaultHomeTeamId.Value,
                    LeagueId    = SeasonBuilder.DefaultLeagueId.Value,
                    Year        = 2024,
                    DivisionId  = SeasonBuilder.DefaultDivisionId.Value,
                    ConferenceId = SeasonBuilder.DefaultConferenceId.Value
                }
            ]
        };

        var result = _rehydrator.Rehydrate(model);

        Assert.That(result.IsError, Is.False);
        var ts = result.Value.TeamSeasons.Single();
        Assert.That(ts.TeamId, Is.EqualTo(SeasonBuilder.DefaultHomeTeamId));
        Assert.That(ts.DivisionId, Is.EqualTo(SeasonBuilder.DefaultDivisionId));
        Assert.That(ts.ConferenceId, Is.EqualTo(SeasonBuilder.DefaultConferenceId));
    }

    [Test]
    public void Rehydrate_DoesNotRaiseDomainEvents()
    {
        var model = new SeasonPersistenceModel
        {
            LeagueId    = SeasonBuilder.DefaultLeagueId.Value,
            Year        = 2024,
            TeamSeasons = []
        };

        var season = _rehydrator.Rehydrate(model).Value;

        Assert.That(season.DomainEvents, Is.Empty);
    }

    // ── Round-trip tests ──────────────────────────────────────────────────────

    [Test]
    public void RoundTrip_EmptySeason_PreservesIdentity()
    {
        var original = SeasonBuilder.Empty(2024);
        original.ClearDomainEvents();

        var model = new SeasonPersistenceModel();
        _mapper.Map(original, model);
        var roundTripped = _rehydrator.Rehydrate(model).Value;

        Assert.That(roundTripped.Id.LeagueId, Is.EqualTo(original.Id.LeagueId));
        Assert.That(roundTripped.Id.Year, Is.EqualTo(original.Id.Year));
        Assert.That(roundTripped.TeamSeasons, Is.Empty);
    }

    [Test]
    public void RoundTrip_SeasonWithTeams_PreservesAllTeamSeasons()
    {
        var original = SeasonBuilder.WithTwoTeams(2025);

        var model = new SeasonPersistenceModel();
        _mapper.Map(original, model);
        var roundTripped = _rehydrator.Rehydrate(model).Value;

        Assert.That(roundTripped.TeamSeasons, Has.Count.EqualTo(2));
        Assert.That(roundTripped.ContainsTeam(SeasonBuilder.DefaultHomeTeamId), Is.True);
        Assert.That(roundTripped.ContainsTeam(SeasonBuilder.DefaultAwayTeamId), Is.True);
    }

    [Test]
    public void RoundTrip_TeamSeason_PreservesDivisionAndConference()
    {
        var original = SeasonBuilder.Empty(2024);
        original.AddTeam(SeasonBuilder.DefaultHomeTeamId, SeasonBuilder.DefaultDivisionId,
            SeasonBuilder.DefaultConferenceId);

        var model = new SeasonPersistenceModel();
        _mapper.Map(original, model);
        var roundTripped = _rehydrator.Rehydrate(model).Value;

        var ts = roundTripped.FindTeamSeason(SeasonBuilder.DefaultHomeTeamId)!;
        Assert.That(ts.DivisionId, Is.EqualTo(SeasonBuilder.DefaultDivisionId));
        Assert.That(ts.ConferenceId, Is.EqualTo(SeasonBuilder.DefaultConferenceId));
    }
}
