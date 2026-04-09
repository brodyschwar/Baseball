using SeasonService.Domain.Enums;
using SeasonService.Domain.ValueObjects;

namespace SeasonServiceTests.Builders;

public static class ScheduledGameBuilder
{
    public static readonly SeasonId DefaultSeasonId =
        new(SeasonBuilder.DefaultLeagueId, 2024);

    public static readonly StadiumId DefaultStadiumId =
        StadiumId.From(Guid.Parse("22222222-2222-2222-2222-222222222222"));

    public static readonly DateTimeOffset DefaultScheduledAt =
        new(2024, 7, 4, 19, 10, 0, TimeSpan.Zero);

    /// <summary>Creates a valid game in Scheduled status with events cleared.</summary>
    public static SeasonService.Domain.ScheduledGame.ScheduledGame Scheduled(
        SeasonId? seasonId = null,
        TeamId? homeTeamId = null,
        TeamId? awayTeamId = null,
        StadiumId? stadiumId = null,
        DateTimeOffset? scheduledAt = null,
        GameType gameType = GameType.RegularSeason)
    {
        var game = SeasonService.Domain.ScheduledGame.ScheduledGame.Schedule(
            seasonId ?? DefaultSeasonId,
            homeTeamId ?? SeasonBuilder.DefaultHomeTeamId,
            awayTeamId ?? SeasonBuilder.DefaultAwayTeamId,
            stadiumId ?? DefaultStadiumId,
            scheduledAt ?? DefaultScheduledAt,
            gameType).Value;

        game.ClearDomainEvents();
        return game;
    }
}
