namespace SeasonService.Domain.Enums;

/// <summary>
/// Mutable status of a <see cref="ScheduledGame.ScheduledGame"/>. The only state that
/// changes after a game is created other than <c>ScheduledAt</c>.
/// </summary>
public enum GameStatus
{
    Scheduled = 1,
    Postponed = 2,
    Cancelled = 3,
}
