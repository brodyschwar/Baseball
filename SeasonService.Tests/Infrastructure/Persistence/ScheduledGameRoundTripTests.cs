using SeasonService.Domain.Enums;
using SeasonService.Domain.ValueObjects;
using SeasonService.Infrastructure.Persistence.Mappers;
using SeasonService.Infrastructure.Persistence.PersistenceModels;
using SeasonServiceTests.Builders;

namespace SeasonServiceTests.Infrastructure.Persistence;

[TestFixture]
public class ScheduledGameRoundTripTests
{
    private ScheduledGameMapper _mapper = null!;
    private ScheduledGameRehydrator _rehydrator = null!;

    [SetUp]
    public void SetUp()
    {
        _mapper     = new ScheduledGameMapper();
        _rehydrator = new ScheduledGameRehydrator();
    }

    // ── Mapper tests ──────────────────────────────────────────────────────────

    [Test]
    public void Map_DefaultGame_SetsAllScalarFields()
    {
        var game  = ScheduledGameBuilder.Scheduled();
        var model = new ScheduledGamePersistenceModel();

        var result = _mapper.Map(game, model);

        Assert.That(result.IsError, Is.False);
        Assert.That(model.Id, Is.EqualTo(game.Id.Value));
        Assert.That(model.LeagueId, Is.EqualTo(ScheduledGameBuilder.DefaultSeasonId.LeagueId.Value));
        Assert.That(model.Year, Is.EqualTo(ScheduledGameBuilder.DefaultSeasonId.Year));
        Assert.That(model.HomeTeamId, Is.EqualTo(SeasonBuilder.DefaultHomeTeamId.Value));
        Assert.That(model.AwayTeamId, Is.EqualTo(SeasonBuilder.DefaultAwayTeamId.Value));
        Assert.That(model.StadiumId, Is.EqualTo(ScheduledGameBuilder.DefaultStadiumId.Value));
        Assert.That(model.ScheduledAt, Is.EqualTo(ScheduledGameBuilder.DefaultScheduledAt));
        Assert.That(model.GameType, Is.EqualTo((int)GameType.RegularSeason));
        Assert.That(model.Status, Is.EqualTo((int)GameStatus.Scheduled));
    }

    [Test]
    public void Map_CancelledGame_StoresCorrectStatus()
    {
        var game = ScheduledGameBuilder.Scheduled();
        game.Cancel();
        var model = new ScheduledGamePersistenceModel();

        _mapper.Map(game, model);

        Assert.That(model.Status, Is.EqualTo((int)GameStatus.Cancelled));
    }

    [Test]
    public void Map_PostponedGame_StoresCorrectStatus()
    {
        var game = ScheduledGameBuilder.Scheduled();
        game.MarkPostponed();
        var model = new ScheduledGamePersistenceModel();

        _mapper.Map(game, model);

        Assert.That(model.Status, Is.EqualTo((int)GameStatus.Postponed));
    }

    [Test]
    public void Map_RescheduledGame_UpdatesScheduledAt()
    {
        var newTime = new DateTimeOffset(2024, 8, 1, 18, 0, 0, TimeSpan.Zero);
        var game    = ScheduledGameBuilder.Scheduled();
        game.Reschedule(newTime);
        var model = new ScheduledGamePersistenceModel();

        _mapper.Map(game, model);

        Assert.That(model.ScheduledAt, Is.EqualTo(newTime));
    }

    [Test]
    public void Map_SpringTrainingGame_StoresCorrectGameType()
    {
        var game  = ScheduledGameBuilder.Scheduled(gameType: GameType.SpringTraining);
        var model = new ScheduledGamePersistenceModel();

        _mapper.Map(game, model);

        Assert.That(model.GameType, Is.EqualTo((int)GameType.SpringTraining));
    }

    // ── Rehydrator tests ──────────────────────────────────────────────────────

    [Test]
    public void Rehydrate_Model_ReturnsGameWithCorrectId()
    {
        var id    = Guid.NewGuid();
        var model = BuildDefaultModel(id);

        var result = _rehydrator.Rehydrate(model);

        Assert.That(result.IsError, Is.False);
        Assert.That(result.Value.Id.Value, Is.EqualTo(id));
    }

    [Test]
    public void Rehydrate_Model_RestoresAllFields()
    {
        var id    = Guid.NewGuid();
        var model = BuildDefaultModel(id, status: GameStatus.Postponed);

        var game = _rehydrator.Rehydrate(model).Value;

        Assert.That(game.SeasonId, Is.EqualTo(ScheduledGameBuilder.DefaultSeasonId));
        Assert.That(game.HomeTeamId, Is.EqualTo(SeasonBuilder.DefaultHomeTeamId));
        Assert.That(game.AwayTeamId, Is.EqualTo(SeasonBuilder.DefaultAwayTeamId));
        Assert.That(game.StadiumId, Is.EqualTo(ScheduledGameBuilder.DefaultStadiumId));
        Assert.That(game.ScheduledAt, Is.EqualTo(ScheduledGameBuilder.DefaultScheduledAt));
        Assert.That(game.GameType, Is.EqualTo(GameType.RegularSeason));
        Assert.That(game.Status, Is.EqualTo(GameStatus.Postponed));
    }

    [Test]
    public void Rehydrate_DoesNotRaiseDomainEvents()
    {
        var model = BuildDefaultModel(Guid.NewGuid());

        var game = _rehydrator.Rehydrate(model).Value;

        Assert.That(game.DomainEvents, Is.Empty);
    }

    // ── Round-trip tests ──────────────────────────────────────────────────────

    [Test]
    public void RoundTrip_ScheduledGame_PreservesAllScalars()
    {
        var original = ScheduledGameBuilder.Scheduled();
        original.ClearDomainEvents();

        var model = new ScheduledGamePersistenceModel();
        _mapper.Map(original, model);
        var roundTripped = _rehydrator.Rehydrate(model).Value;

        Assert.That(roundTripped.Id, Is.EqualTo(original.Id));
        Assert.That(roundTripped.SeasonId, Is.EqualTo(original.SeasonId));
        Assert.That(roundTripped.HomeTeamId, Is.EqualTo(original.HomeTeamId));
        Assert.That(roundTripped.AwayTeamId, Is.EqualTo(original.AwayTeamId));
        Assert.That(roundTripped.StadiumId, Is.EqualTo(original.StadiumId));
        Assert.That(roundTripped.ScheduledAt, Is.EqualTo(original.ScheduledAt));
        Assert.That(roundTripped.GameType, Is.EqualTo(original.GameType));
        Assert.That(roundTripped.Status, Is.EqualTo(original.Status));
    }

    [Test]
    public void RoundTrip_AfterCancel_PreservesCancelledStatus()
    {
        var original = ScheduledGameBuilder.Scheduled();
        original.Cancel();

        var model = new ScheduledGamePersistenceModel();
        _mapper.Map(original, model);
        var roundTripped = _rehydrator.Rehydrate(model).Value;

        Assert.That(roundTripped.Status, Is.EqualTo(GameStatus.Cancelled));
    }

    [Test]
    public void RoundTrip_AfterReschedule_PreservesNewScheduledAt()
    {
        var newTime  = new DateTimeOffset(2024, 9, 15, 13, 5, 0, TimeSpan.Zero);
        var original = ScheduledGameBuilder.Scheduled();
        original.Reschedule(newTime);

        var model = new ScheduledGamePersistenceModel();
        _mapper.Map(original, model);
        var roundTripped = _rehydrator.Rehydrate(model).Value;

        Assert.That(roundTripped.ScheduledAt, Is.EqualTo(newTime));
    }

    [Test]
    public void RoundTrip_DifferentGameTypes_PreservesEachType(
        [Values(
            GameType.SpringTraining,
            GameType.RegularSeason,
            GameType.WildCard,
            GameType.DivisionSeries,
            GameType.ChampionshipSeries,
            GameType.WorldSeries,
            GameType.AllStar)]
        GameType gameType)
    {
        var original = ScheduledGameBuilder.Scheduled(gameType: gameType);
        var model = new ScheduledGamePersistenceModel();

        _mapper.Map(original, model);
        var roundTripped = _rehydrator.Rehydrate(model).Value;

        Assert.That(roundTripped.GameType, Is.EqualTo(gameType));
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static ScheduledGamePersistenceModel BuildDefaultModel(
        Guid id,
        GameStatus status = GameStatus.Scheduled) =>
        new()
        {
            Id          = id,
            LeagueId    = ScheduledGameBuilder.DefaultSeasonId.LeagueId.Value,
            Year        = ScheduledGameBuilder.DefaultSeasonId.Year,
            HomeTeamId  = SeasonBuilder.DefaultHomeTeamId.Value,
            AwayTeamId  = SeasonBuilder.DefaultAwayTeamId.Value,
            StadiumId   = ScheduledGameBuilder.DefaultStadiumId.Value,
            ScheduledAt = ScheduledGameBuilder.DefaultScheduledAt,
            GameType    = (int)GameType.RegularSeason,
            Status      = (int)status
        };
}
