using ErrorOr;

namespace SeasonService.Domain.ScheduledGame;

/// <summary>
/// Typed errors returned by <see cref="ScheduledGame"/> aggregate methods.
/// </summary>
public static class ScheduledGameDomainErrors
{
    public static Error HomeAndAwayTeamMustDiffer =>
        Error.Validation(
            "ScheduledGame.HomeAndAwayTeamMustDiffer",
            "Home team and away team must be different teams.");

    public static Error CannotRescheduleCancelledGame =>
        Error.Conflict(
            "ScheduledGame.CannotRescheduleCancelledGame",
            "A cancelled game cannot be rescheduled.");

    public static Error GameAlreadyCancelled =>
        Error.Conflict(
            "ScheduledGame.GameAlreadyCancelled",
            "The game has already been cancelled.");

    public static Error CanOnlyPostponeScheduledGame =>
        Error.Validation(
            "ScheduledGame.CanOnlyPostponeScheduledGame",
            "Only a game in Scheduled status can be marked as postponed.");
}
