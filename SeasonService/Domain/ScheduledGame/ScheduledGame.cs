using ErrorOr;
using SeasonService.Domain.Enums;
using SeasonService.Domain.Events;
using SeasonService.Domain.ValueObjects;

namespace SeasonService.Domain.ScheduledGame;

/// <summary>
/// Aggregate root for a single scheduled game slot. Owns the mutable state of a game
/// (status, reschedule history) but holds no reference data — teams, stadium, and
/// season are all foreign references stored as Guid-backed value objects.
///
/// This is a separate aggregate root from <c>Season</c> to avoid loading thousands of
/// game records when a team-alignment query on the season is all that is needed. See
/// SeasonService/CLAUDE.md for the full rationale.
///
/// Cross-aggregate invariant enforcement (both teams must be in the season) is performed
/// at the Application layer by the <c>ScheduleGame</c> command handler before this
/// factory is invoked.
/// </summary>
public class ScheduledGame : AggregateRoot<ScheduledGameId>
{
    private ScheduledGame(
        ScheduledGameId id,
        SeasonId seasonId,
        TeamId homeTeamId,
        TeamId awayTeamId,
        StadiumId stadiumId,
        DateTimeOffset scheduledAt,
        GameType gameType,
        GameStatus status)
        : base(id)
    {
        SeasonId = seasonId;
        HomeTeamId = homeTeamId;
        AwayTeamId = awayTeamId;
        StadiumId = stadiumId;
        ScheduledAt = scheduledAt;
        GameType = gameType;
        Status = status;
    }

    // ── Properties ────────────────────────────────────────────────────────────

    public SeasonId SeasonId { get; }
    public TeamId HomeTeamId { get; }
    public TeamId AwayTeamId { get; }
    public StadiumId StadiumId { get; }
    public DateTimeOffset ScheduledAt { get; private set; }
    public GameType GameType { get; }
    public GameStatus Status { get; private set; }

    // ── Factories ─────────────────────────────────────────────────────────────

    /// <summary>
    /// Creates a new scheduled game slot. Raises <see cref="GameScheduled"/>.
    /// The caller (command handler) is responsible for verifying that both teams are
    /// enrolled in the season and that the stadium was active on the scheduled date.
    /// </summary>
    public static ErrorOr<ScheduledGame> Schedule(
        SeasonId seasonId,
        TeamId homeTeamId,
        TeamId awayTeamId,
        StadiumId stadiumId,
        DateTimeOffset scheduledAt,
        GameType gameType,
        TimeProvider? timeProvider = null)
    {
        if (homeTeamId == awayTeamId)
            return ScheduledGameDomainErrors.HomeAndAwayTeamMustDiffer;

        var id = ScheduledGameId.New();
        var game = new ScheduledGame(id, seasonId, homeTeamId, awayTeamId,
            stadiumId, scheduledAt, gameType, GameStatus.Scheduled);

        game.Raise(new GameScheduled(id, seasonId, homeTeamId, awayTeamId, stadiumId,
            scheduledAt, gameType, (timeProvider ?? TimeProvider.System).GetUtcNow()));
        return game;
    }

    /// <summary>
    /// Reconstructs a <see cref="ScheduledGame"/> from persisted state. Does not raise
    /// any domain events. Used by Infrastructure rehydrators.
    /// </summary>
    public static ScheduledGame Rehydrate(
        ScheduledGameId id,
        SeasonId seasonId,
        TeamId homeTeamId,
        TeamId awayTeamId,
        StadiumId stadiumId,
        DateTimeOffset scheduledAt,
        GameType gameType,
        GameStatus status)
    {
        var game = new ScheduledGame(id, seasonId, homeTeamId, awayTeamId,
            stadiumId, scheduledAt, gameType, status);
        game.ClearDomainEvents();
        return game;
    }

    // ── Behaviour Methods ─────────────────────────────────────────────────────

    /// <summary>
    /// Moves the game to a new date/time. A cancelled game cannot be rescheduled.
    /// Raises <see cref="GameRescheduled"/>.
    /// </summary>
    public ErrorOr<Success> Reschedule(
        DateTimeOffset newScheduledAt,
        TimeProvider? timeProvider = null)
    {
        if (Status == GameStatus.Cancelled)
            return ScheduledGameDomainErrors.CannotRescheduleCancelledGame;

        var previous = ScheduledAt;
        ScheduledAt = newScheduledAt;
        Raise(new GameRescheduled(Id, SeasonId, previous, newScheduledAt,
            (timeProvider ?? TimeProvider.System).GetUtcNow()));
        return Result.Success;
    }

    /// <summary>
    /// Permanently cancels the game. Idempotent-guarded — returns a conflict error
    /// if the game is already cancelled. Raises <see cref="GameCancelled"/>.
    /// </summary>
    public ErrorOr<Success> Cancel(TimeProvider? timeProvider = null)
    {
        if (Status == GameStatus.Cancelled)
            return ScheduledGameDomainErrors.GameAlreadyCancelled;

        Status = GameStatus.Cancelled;
        Raise(new GameCancelled(Id, SeasonId,
            (timeProvider ?? TimeProvider.System).GetUtcNow()));
        return Result.Success;
    }

    /// <summary>
    /// Marks the game as postponed (no known makeup date). Only a game in
    /// <see cref="GameStatus.Scheduled"/> status can be postponed. Raises
    /// <see cref="GamePostponed"/>.
    /// </summary>
    public ErrorOr<Success> MarkPostponed(TimeProvider? timeProvider = null)
    {
        if (Status != GameStatus.Scheduled)
            return ScheduledGameDomainErrors.CanOnlyPostponeScheduledGame;

        Status = GameStatus.Postponed;
        Raise(new GamePostponed(Id, SeasonId, ScheduledAt,
            (timeProvider ?? TimeProvider.System).GetUtcNow()));
        return Result.Success;
    }
}
