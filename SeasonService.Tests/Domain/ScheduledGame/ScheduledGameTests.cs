using Microsoft.Extensions.Time.Testing;
using SeasonService.Domain.Enums;
using SeasonService.Domain.Events;
using SeasonService.Domain.ValueObjects;
using SeasonServiceTests.Builders;

namespace SeasonServiceTests.Domain.ScheduledGame;

[TestFixture]
public class ScheduledGameTests
{
    // ── Schedule factory ──────────────────────────────────────────────────────

    [Test]
    public void TestSchedule_WhenValid_ReturnsGameAndRaisesEvent()
    {
        var result = SeasonService.Domain.ScheduledGame.ScheduledGame.Schedule(
            ScheduledGameBuilder.DefaultSeasonId,
            SeasonBuilder.DefaultHomeTeamId,
            SeasonBuilder.DefaultAwayTeamId,
            ScheduledGameBuilder.DefaultStadiumId,
            ScheduledGameBuilder.DefaultScheduledAt,
            GameType.RegularSeason);

        Assert.That(result.IsError, Is.False);
        var game = result.Value;
        Assert.That(game.SeasonId, Is.EqualTo(ScheduledGameBuilder.DefaultSeasonId));
        Assert.That(game.HomeTeamId, Is.EqualTo(SeasonBuilder.DefaultHomeTeamId));
        Assert.That(game.AwayTeamId, Is.EqualTo(SeasonBuilder.DefaultAwayTeamId));
        Assert.That(game.StadiumId, Is.EqualTo(ScheduledGameBuilder.DefaultStadiumId));
        Assert.That(game.ScheduledAt, Is.EqualTo(ScheduledGameBuilder.DefaultScheduledAt));
        Assert.That(game.GameType, Is.EqualTo(GameType.RegularSeason));
        Assert.That(game.Status, Is.EqualTo(GameStatus.Scheduled));
        Assert.That(game.Id.Value, Is.Not.EqualTo(Guid.Empty));
        Assert.That(game.DomainEvents, Has.Some.InstanceOf<GameScheduled>());
    }

    [TestCase(GameType.SpringTraining)]
    [TestCase(GameType.RegularSeason)]
    [TestCase(GameType.WildCard)]
    [TestCase(GameType.DivisionSeries)]
    [TestCase(GameType.ChampionshipSeries)]
    [TestCase(GameType.WorldSeries)]
    [TestCase(GameType.AllStar)]
    public void TestSchedule_AllGameTypes_Succeed(GameType gameType)
    {
        var result = SeasonService.Domain.ScheduledGame.ScheduledGame.Schedule(
            ScheduledGameBuilder.DefaultSeasonId,
            SeasonBuilder.DefaultHomeTeamId,
            SeasonBuilder.DefaultAwayTeamId,
            ScheduledGameBuilder.DefaultStadiumId,
            ScheduledGameBuilder.DefaultScheduledAt,
            gameType);

        Assert.That(result.IsError, Is.False);
        Assert.That(result.Value.GameType, Is.EqualTo(gameType));
    }

    [Test]
    public void TestSchedule_GameScheduledEvent_CarriesCorrectPayload()
    {
        var game = SeasonService.Domain.ScheduledGame.ScheduledGame.Schedule(
            ScheduledGameBuilder.DefaultSeasonId,
            SeasonBuilder.DefaultHomeTeamId,
            SeasonBuilder.DefaultAwayTeamId,
            ScheduledGameBuilder.DefaultStadiumId,
            ScheduledGameBuilder.DefaultScheduledAt,
            GameType.RegularSeason).Value;

        var evt = game.DomainEvents.OfType<GameScheduled>().Single();
        Assert.That(evt.ScheduledGameId, Is.EqualTo(game.Id));
        Assert.That(evt.SeasonId, Is.EqualTo(ScheduledGameBuilder.DefaultSeasonId));
        Assert.That(evt.HomeTeamId, Is.EqualTo(SeasonBuilder.DefaultHomeTeamId));
        Assert.That(evt.AwayTeamId, Is.EqualTo(SeasonBuilder.DefaultAwayTeamId));
        Assert.That(evt.StadiumId, Is.EqualTo(ScheduledGameBuilder.DefaultStadiumId));
        Assert.That(evt.ScheduledAt, Is.EqualTo(ScheduledGameBuilder.DefaultScheduledAt));
        Assert.That(evt.GameType, Is.EqualTo(GameType.RegularSeason));
    }

    [Test]
    public void TestSchedule_WhenHomeAndAwayAreSameTeam_ReturnsValidationError()
    {
        var sameTeam = SeasonBuilder.DefaultHomeTeamId;

        var result = SeasonService.Domain.ScheduledGame.ScheduledGame.Schedule(
            ScheduledGameBuilder.DefaultSeasonId,
            sameTeam,
            sameTeam,
            ScheduledGameBuilder.DefaultStadiumId,
            ScheduledGameBuilder.DefaultScheduledAt,
            GameType.RegularSeason);

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("ScheduledGame.HomeAndAwayTeamMustDiffer"));
    }

    [Test]
    public void TestSchedule_TwoCallsWithSameInputs_ProduceDifferentIds()
    {
        var g1 = SeasonService.Domain.ScheduledGame.ScheduledGame.Schedule(
            ScheduledGameBuilder.DefaultSeasonId, SeasonBuilder.DefaultHomeTeamId,
            SeasonBuilder.DefaultAwayTeamId, ScheduledGameBuilder.DefaultStadiumId,
            ScheduledGameBuilder.DefaultScheduledAt, GameType.RegularSeason).Value;

        var g2 = SeasonService.Domain.ScheduledGame.ScheduledGame.Schedule(
            ScheduledGameBuilder.DefaultSeasonId, SeasonBuilder.DefaultHomeTeamId,
            SeasonBuilder.DefaultAwayTeamId, ScheduledGameBuilder.DefaultStadiumId,
            ScheduledGameBuilder.DefaultScheduledAt, GameType.RegularSeason).Value;

        Assert.That(g1.Id, Is.Not.EqualTo(g2.Id));
    }

    // ── Rehydrate ─────────────────────────────────────────────────────────────

    [Test]
    public void TestRehydrate_DoesNotRaiseDomainEvents()
    {
        var game = SeasonService.Domain.ScheduledGame.ScheduledGame.Rehydrate(
            ScheduledGameId.New(),
            ScheduledGameBuilder.DefaultSeasonId,
            SeasonBuilder.DefaultHomeTeamId,
            SeasonBuilder.DefaultAwayTeamId,
            ScheduledGameBuilder.DefaultStadiumId,
            ScheduledGameBuilder.DefaultScheduledAt,
            GameType.RegularSeason,
            GameStatus.Scheduled);

        Assert.That(game.DomainEvents, Is.Empty);
    }

    [TestCase(GameStatus.Scheduled)]
    [TestCase(GameStatus.Postponed)]
    [TestCase(GameStatus.Cancelled)]
    public void TestRehydrate_PreservesStatus(GameStatus status)
    {
        var game = SeasonService.Domain.ScheduledGame.ScheduledGame.Rehydrate(
            ScheduledGameId.New(),
            ScheduledGameBuilder.DefaultSeasonId,
            SeasonBuilder.DefaultHomeTeamId,
            SeasonBuilder.DefaultAwayTeamId,
            ScheduledGameBuilder.DefaultStadiumId,
            ScheduledGameBuilder.DefaultScheduledAt,
            GameType.RegularSeason,
            status);

        Assert.That(game.Status, Is.EqualTo(status));
        Assert.That(game.DomainEvents, Is.Empty);
    }

    // ── Reschedule ────────────────────────────────────────────────────────────

    [Test]
    public void TestReschedule_WhenScheduled_UpdatesDateAndRaisesEvent()
    {
        var game = ScheduledGameBuilder.Scheduled();
        var newDate = ScheduledGameBuilder.DefaultScheduledAt.AddDays(7);

        var result = game.Reschedule(newDate);

        Assert.That(result.IsError, Is.False);
        Assert.That(game.ScheduledAt, Is.EqualTo(newDate));
        Assert.That(game.DomainEvents, Has.Some.InstanceOf<GameRescheduled>());
    }

    [Test]
    public void TestReschedule_WhenPostponed_SucceedsAndRaisesEvent()
    {
        var game = ScheduledGameBuilder.Scheduled();
        game.MarkPostponed();
        game.ClearDomainEvents();
        var newDate = ScheduledGameBuilder.DefaultScheduledAt.AddDays(14);

        var result = game.Reschedule(newDate);

        Assert.That(result.IsError, Is.False);
        Assert.That(game.ScheduledAt, Is.EqualTo(newDate));
        Assert.That(game.DomainEvents, Has.Some.InstanceOf<GameRescheduled>());
    }

    [Test]
    public void TestReschedule_Event_CarriesCorrectPayload()
    {
        var game = ScheduledGameBuilder.Scheduled();
        var originalDate = game.ScheduledAt;
        var newDate = originalDate.AddDays(7);
        game.Reschedule(newDate);

        var evt = game.DomainEvents.OfType<GameRescheduled>().Single();
        Assert.That(evt.ScheduledGameId, Is.EqualTo(game.Id));
        Assert.That(evt.SeasonId, Is.EqualTo(game.SeasonId));
        Assert.That(evt.PreviousScheduledAt, Is.EqualTo(originalDate));
        Assert.That(evt.NewScheduledAt, Is.EqualTo(newDate));
    }

    [Test]
    public void TestReschedule_WhenCancelled_ReturnsConflictError()
    {
        var game = ScheduledGameBuilder.Scheduled();
        game.Cancel();
        game.ClearDomainEvents();

        var result = game.Reschedule(ScheduledGameBuilder.DefaultScheduledAt.AddDays(7));

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Type, Is.EqualTo(ErrorOr.ErrorType.Conflict));
        Assert.That(result.FirstError.Code, Is.EqualTo("ScheduledGame.CannotRescheduleCancelledGame"));
        Assert.That(game.DomainEvents, Is.Empty);
    }

    // ── Cancel ────────────────────────────────────────────────────────────────

    [Test]
    public void TestCancel_WhenScheduled_CancelsAndRaisesEvent()
    {
        var game = ScheduledGameBuilder.Scheduled();

        var result = game.Cancel();

        Assert.That(result.IsError, Is.False);
        Assert.That(game.Status, Is.EqualTo(GameStatus.Cancelled));
        Assert.That(game.DomainEvents, Has.Some.InstanceOf<GameCancelled>());
    }

    [Test]
    public void TestCancel_WhenPostponed_CancelsAndRaisesEvent()
    {
        var game = ScheduledGameBuilder.Scheduled();
        game.MarkPostponed();
        game.ClearDomainEvents();

        var result = game.Cancel();

        Assert.That(result.IsError, Is.False);
        Assert.That(game.Status, Is.EqualTo(GameStatus.Cancelled));
        Assert.That(game.DomainEvents, Has.Some.InstanceOf<GameCancelled>());
    }

    [Test]
    public void TestCancel_Event_CarriesCorrectPayload()
    {
        var game = ScheduledGameBuilder.Scheduled();
        game.Cancel();

        var evt = game.DomainEvents.OfType<GameCancelled>().Single();
        Assert.That(evt.ScheduledGameId, Is.EqualTo(game.Id));
        Assert.That(evt.SeasonId, Is.EqualTo(game.SeasonId));
    }

    [Test]
    public void TestCancel_WhenAlreadyCancelled_ReturnsConflict()
    {
        var game = ScheduledGameBuilder.Scheduled();
        game.Cancel();
        game.ClearDomainEvents();

        var result = game.Cancel();

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Type, Is.EqualTo(ErrorOr.ErrorType.Conflict));
        Assert.That(result.FirstError.Code, Is.EqualTo("ScheduledGame.GameAlreadyCancelled"));
        Assert.That(game.DomainEvents, Is.Empty);
    }

    // ── MarkPostponed ─────────────────────────────────────────────────────────

    [Test]
    public void TestMarkPostponed_WhenScheduled_PostponesAndRaisesEvent()
    {
        var game = ScheduledGameBuilder.Scheduled();

        var result = game.MarkPostponed();

        Assert.That(result.IsError, Is.False);
        Assert.That(game.Status, Is.EqualTo(GameStatus.Postponed));
        Assert.That(game.DomainEvents, Has.Some.InstanceOf<GamePostponed>());
    }

    [Test]
    public void TestMarkPostponed_Event_CarriesCorrectPayload()
    {
        var game = ScheduledGameBuilder.Scheduled();
        var originalAt = game.ScheduledAt;
        game.MarkPostponed();

        var evt = game.DomainEvents.OfType<GamePostponed>().Single();
        Assert.That(evt.ScheduledGameId, Is.EqualTo(game.Id));
        Assert.That(evt.SeasonId, Is.EqualTo(game.SeasonId));
        Assert.That(evt.OriginalScheduledAt, Is.EqualTo(originalAt));
    }

    [Test]
    public void TestMarkPostponed_WhenAlreadyPostponed_ReturnsValidationError()
    {
        var game = ScheduledGameBuilder.Scheduled();
        game.MarkPostponed();
        game.ClearDomainEvents();

        var result = game.MarkPostponed();

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("ScheduledGame.CanOnlyPostponeScheduledGame"));
        Assert.That(game.DomainEvents, Is.Empty);
    }

    [Test]
    public void TestMarkPostponed_WhenCancelled_ReturnsValidationError()
    {
        var game = ScheduledGameBuilder.Scheduled();
        game.Cancel();
        game.ClearDomainEvents();

        var result = game.MarkPostponed();

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("ScheduledGame.CanOnlyPostponeScheduledGame"));
        Assert.That(game.DomainEvents, Is.Empty);
    }

    // ── TimeProvider injection ─────────────────────────────────────────────────

    [Test]
    public void TestSchedule_UsesProvidedTimeProvider()
    {
        var fixedTime = new DateTimeOffset(2024, 7, 4, 0, 0, 0, TimeSpan.Zero);
        var fakeTime = new FakeTimeProvider(fixedTime);

        var game = SeasonService.Domain.ScheduledGame.ScheduledGame.Schedule(
            ScheduledGameBuilder.DefaultSeasonId,
            SeasonBuilder.DefaultHomeTeamId,
            SeasonBuilder.DefaultAwayTeamId,
            ScheduledGameBuilder.DefaultStadiumId,
            ScheduledGameBuilder.DefaultScheduledAt,
            GameType.RegularSeason,
            fakeTime).Value;

        var evt = game.DomainEvents.OfType<GameScheduled>().Single();
        Assert.That(evt.OccurredAt, Is.EqualTo(fixedTime));
    }
}
