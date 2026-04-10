using Microsoft.Extensions.Time.Testing;
using SeasonService.Application.Mappers;
using SeasonService.Domain.Enums;
using SeasonService.Domain.Events;
using SeasonServiceTests.Builders;
using Contract = Baseball.Contracts.Season.Events;

namespace SeasonServiceTests.Application.Mappers;

[TestFixture]
public class SeasonOutboxEventMapperTests
{
    private SeasonOutboxEventMapper _mapper = null!;
    private FakeTimeProvider _clock = null!;

    [SetUp]
    public void SetUp()
    {
        _mapper = new SeasonOutboxEventMapper();
        _clock  = new FakeTimeProvider();
    }

    // ── SeasonCreated ─────────────────────────────────────────────────────────

    [Test]
    public void ToContract_SeasonCreated_MapsAllFields()
    {
        var season = SeasonBuilder.Empty(2024);
        var domainEvent = season.DomainEvents.OfType<SeasonCreated>().Single();

        var result = _mapper.ToContract(domainEvent);

        Assert.That(result, Is.InstanceOf<Contract.SeasonCreated>());
        var contract = (Contract.SeasonCreated)result;
        Assert.That(contract.LeagueId,   Is.EqualTo(SeasonBuilder.DefaultLeagueId.Value));
        Assert.That(contract.Year,       Is.EqualTo(2024));
        Assert.That(contract.OccurredAt, Is.EqualTo(domainEvent.OccurredAt));
    }

    // ── TeamAddedToSeason ─────────────────────────────────────────────────────

    [Test]
    public void ToContract_TeamAddedToSeason_MapsAllFields()
    {
        var season = SeasonBuilder.Empty(2024);
        season.AddTeam(
            SeasonBuilder.DefaultHomeTeamId,
            SeasonBuilder.DefaultDivisionId,
            SeasonBuilder.DefaultConferenceId);
        var domainEvent = season.DomainEvents.OfType<TeamAddedToSeason>().Single();

        var result = _mapper.ToContract(domainEvent);

        Assert.That(result, Is.InstanceOf<Contract.TeamAddedToSeason>());
        var contract = (Contract.TeamAddedToSeason)result;
        Assert.That(contract.LeagueId,     Is.EqualTo(SeasonBuilder.DefaultLeagueId.Value));
        Assert.That(contract.Year,         Is.EqualTo(2024));
        Assert.That(contract.TeamId,       Is.EqualTo(SeasonBuilder.DefaultHomeTeamId.Value));
        Assert.That(contract.DivisionId,   Is.EqualTo(SeasonBuilder.DefaultDivisionId.Value));
        Assert.That(contract.ConferenceId, Is.EqualTo(SeasonBuilder.DefaultConferenceId.Value));
        Assert.That(contract.OccurredAt,   Is.EqualTo(domainEvent.OccurredAt));
    }

    // ── TeamRemovedFromSeason ─────────────────────────────────────────────────

    [Test]
    public void ToContract_TeamRemovedFromSeason_MapsAllFields()
    {
        var season = SeasonBuilder.WithTwoTeams(2024);
        season.RemoveTeam(SeasonBuilder.DefaultHomeTeamId);
        var domainEvent = season.DomainEvents.OfType<TeamRemovedFromSeason>().Single();

        var result = _mapper.ToContract(domainEvent);

        Assert.That(result, Is.InstanceOf<Contract.TeamRemovedFromSeason>());
        var contract = (Contract.TeamRemovedFromSeason)result;
        Assert.That(contract.LeagueId,   Is.EqualTo(SeasonBuilder.DefaultLeagueId.Value));
        Assert.That(contract.Year,       Is.EqualTo(2024));
        Assert.That(contract.TeamId,     Is.EqualTo(SeasonBuilder.DefaultHomeTeamId.Value));
        Assert.That(contract.OccurredAt, Is.EqualTo(domainEvent.OccurredAt));
    }

    // ── GameScheduled ─────────────────────────────────────────────────────────

    [Test]
    public void ToContract_GameScheduled_MapsAllFields()
    {
        var freshGame = SeasonService.Domain.ScheduledGame.ScheduledGame.Schedule(
            ScheduledGameBuilder.DefaultSeasonId,
            SeasonBuilder.DefaultHomeTeamId,
            SeasonBuilder.DefaultAwayTeamId,
            ScheduledGameBuilder.DefaultStadiumId,
            ScheduledGameBuilder.DefaultScheduledAt,
            GameType.RegularSeason).Value;
        var domainEvent = freshGame.DomainEvents.OfType<GameScheduled>().Single();

        var result = _mapper.ToContract(domainEvent);

        Assert.That(result, Is.InstanceOf<Contract.GameScheduled>());
        var contract = (Contract.GameScheduled)result;
        Assert.That(contract.ScheduledGameId, Is.EqualTo(freshGame.Id.Value));
        Assert.That(contract.LeagueId,        Is.EqualTo(SeasonBuilder.DefaultLeagueId.Value));
        Assert.That(contract.Year,            Is.EqualTo(2024));
        Assert.That(contract.HomeTeamId,      Is.EqualTo(SeasonBuilder.DefaultHomeTeamId.Value));
        Assert.That(contract.AwayTeamId,      Is.EqualTo(SeasonBuilder.DefaultAwayTeamId.Value));
        Assert.That(contract.StadiumId,       Is.EqualTo(ScheduledGameBuilder.DefaultStadiumId.Value));
        Assert.That(contract.ScheduledAt,     Is.EqualTo(ScheduledGameBuilder.DefaultScheduledAt));
        Assert.That(contract.GameType,        Is.EqualTo(Contract.GameType.RegularSeason));
        Assert.That(contract.OccurredAt,      Is.EqualTo(domainEvent.OccurredAt));
    }

    [Test]
    [TestCase(GameType.SpringTraining,     Contract.GameType.SpringTraining)]
    [TestCase(GameType.WildCard,           Contract.GameType.WildCard)]
    [TestCase(GameType.DivisionSeries,     Contract.GameType.DivisionSeries)]
    [TestCase(GameType.ChampionshipSeries, Contract.GameType.ChampionshipSeries)]
    [TestCase(GameType.WorldSeries,        Contract.GameType.WorldSeries)]
    [TestCase(GameType.AllStar,            Contract.GameType.AllStar)]
    public void ToContract_GameScheduled_GameTypeIsMappedCorrectly(
        GameType domainType, Contract.GameType expectedType)
    {
        var freshGame = SeasonService.Domain.ScheduledGame.ScheduledGame.Schedule(
            ScheduledGameBuilder.DefaultSeasonId,
            SeasonBuilder.DefaultHomeTeamId,
            SeasonBuilder.DefaultAwayTeamId,
            ScheduledGameBuilder.DefaultStadiumId,
            ScheduledGameBuilder.DefaultScheduledAt,
            domainType).Value;
        var domainEvent = freshGame.DomainEvents.OfType<GameScheduled>().Single();

        var contract = (Contract.GameScheduled)_mapper.ToContract(domainEvent);

        Assert.That(contract.GameType, Is.EqualTo(expectedType));
    }

    // ── GameRescheduled ───────────────────────────────────────────────────────

    [Test]
    public void ToContract_GameRescheduled_MapsAllFields()
    {
        var game    = ScheduledGameBuilder.Scheduled();
        var newTime = ScheduledGameBuilder.DefaultScheduledAt.AddDays(7);
        game.Reschedule(newTime, _clock);
        var domainEvent = game.DomainEvents.OfType<GameRescheduled>().Single();

        var result = _mapper.ToContract(domainEvent);

        Assert.That(result, Is.InstanceOf<Contract.GameRescheduled>());
        var contract = (Contract.GameRescheduled)result;
        Assert.That(contract.ScheduledGameId,      Is.EqualTo(game.Id.Value));
        Assert.That(contract.LeagueId,             Is.EqualTo(SeasonBuilder.DefaultLeagueId.Value));
        Assert.That(contract.Year,                 Is.EqualTo(2024));
        Assert.That(contract.PreviousScheduledAt,  Is.EqualTo(ScheduledGameBuilder.DefaultScheduledAt));
        Assert.That(contract.NewScheduledAt,       Is.EqualTo(newTime));
        Assert.That(contract.OccurredAt,           Is.EqualTo(domainEvent.OccurredAt));
    }

    // ── GameCancelled ─────────────────────────────────────────────────────────

    [Test]
    public void ToContract_GameCancelled_MapsAllFields()
    {
        var game = ScheduledGameBuilder.Scheduled();
        game.Cancel(_clock);
        var domainEvent = game.DomainEvents.OfType<GameCancelled>().Single();

        var result = _mapper.ToContract(domainEvent);

        Assert.That(result, Is.InstanceOf<Contract.GameCancelled>());
        var contract = (Contract.GameCancelled)result;
        Assert.That(contract.ScheduledGameId, Is.EqualTo(game.Id.Value));
        Assert.That(contract.LeagueId,        Is.EqualTo(SeasonBuilder.DefaultLeagueId.Value));
        Assert.That(contract.Year,            Is.EqualTo(2024));
        Assert.That(contract.OccurredAt,      Is.EqualTo(domainEvent.OccurredAt));
    }

    // ── GamePostponed ─────────────────────────────────────────────────────────

    [Test]
    public void ToContract_GamePostponed_MapsAllFields()
    {
        var game = ScheduledGameBuilder.Scheduled();
        game.MarkPostponed(_clock);
        var domainEvent = game.DomainEvents.OfType<GamePostponed>().Single();

        var result = _mapper.ToContract(domainEvent);

        Assert.That(result, Is.InstanceOf<Contract.GamePostponed>());
        var contract = (Contract.GamePostponed)result;
        Assert.That(contract.ScheduledGameId,     Is.EqualTo(game.Id.Value));
        Assert.That(contract.LeagueId,            Is.EqualTo(SeasonBuilder.DefaultLeagueId.Value));
        Assert.That(contract.Year,                Is.EqualTo(2024));
        Assert.That(contract.OriginalScheduledAt, Is.EqualTo(ScheduledGameBuilder.DefaultScheduledAt));
        Assert.That(contract.OccurredAt,          Is.EqualTo(domainEvent.OccurredAt));
    }

    // ── Unknown event type ────────────────────────────────────────────────────

    [Test]
    public void ToContract_UnknownEventType_ThrowsInvalidOperationException()
    {
        var unknown = new UnknownTestEvent();
        Assert.Throws<InvalidOperationException>(() => _mapper.ToContract(unknown));
    }

    private sealed class UnknownTestEvent : SeasonService.Domain.IDomainEvent
    {
        public DateTimeOffset OccurredAt => DateTimeOffset.UtcNow;
    }
}
