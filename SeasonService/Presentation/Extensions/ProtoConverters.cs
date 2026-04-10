using Baseball.Contracts.Season.V1;
using Google.Protobuf.WellKnownTypes;
using SeasonService.Domain.Enums;
using ProtoGameType   = Baseball.Contracts.Season.V1.GameType;
using ProtoGameStatus = Baseball.Contracts.Season.V1.GameStatus;
using DomainGameType   = SeasonService.Domain.Enums.GameType;
using DomainGameStatus = SeasonService.Domain.Enums.GameStatus;

namespace SeasonService.Presentation.Extensions;

/// <summary>
/// Stateless conversions between proto wire types and the SeasonService domain types.
/// </summary>
public static class ProtoConverters
{
    // ── Date ──────────────────────────────────────────────────────────────────
    public static bool IsUnset(this Date? date) =>
        date is null or { Year: 0, Month: 0, Day: 0 };

    public static DateOnly ToDateOnly(this Date date) =>
        new(date.Year, date.Month, date.Day);

    public static Date ToProtoDate(this DateOnly date) =>
        new() { Year = date.Year, Month = date.Month, Day = date.Day };

    // ── Timestamp ─────────────────────────────────────────────────────────────
    public static DateTimeOffset ToDateTimeOffset(this Timestamp ts) =>
        ts.ToDateTimeOffset();

    public static Timestamp ToTimestamp(this DateTimeOffset dto) =>
        Timestamp.FromDateTimeOffset(dto);

    // ── GameType ──────────────────────────────────────────────────────────────
    public static DomainGameType ToDomain(this ProtoGameType proto) => proto switch
    {
        ProtoGameType.SpringTraining    => DomainGameType.SpringTraining,
        ProtoGameType.RegularSeason     => DomainGameType.RegularSeason,
        ProtoGameType.WildCard          => DomainGameType.WildCard,
        ProtoGameType.DivisionSeries    => DomainGameType.DivisionSeries,
        ProtoGameType.ChampionshipSeries => DomainGameType.ChampionshipSeries,
        ProtoGameType.WorldSeries       => DomainGameType.WorldSeries,
        ProtoGameType.AllStar           => DomainGameType.AllStar,
        _ => throw new ArgumentOutOfRangeException(nameof(proto), proto, "Unspecified game type.")
    };

    public static ProtoGameType ToProto(this DomainGameType domain) => domain switch
    {
        DomainGameType.SpringTraining    => ProtoGameType.SpringTraining,
        DomainGameType.RegularSeason     => ProtoGameType.RegularSeason,
        DomainGameType.WildCard          => ProtoGameType.WildCard,
        DomainGameType.DivisionSeries    => ProtoGameType.DivisionSeries,
        DomainGameType.ChampionshipSeries => ProtoGameType.ChampionshipSeries,
        DomainGameType.WorldSeries       => ProtoGameType.WorldSeries,
        DomainGameType.AllStar           => ProtoGameType.AllStar,
        _ => ProtoGameType.Unspecified
    };

    // ── GameStatus ────────────────────────────────────────────────────────────
    public static DomainGameStatus ToDomain(this ProtoGameStatus proto) => proto switch
    {
        ProtoGameStatus.Scheduled => DomainGameStatus.Scheduled,
        ProtoGameStatus.Postponed => DomainGameStatus.Postponed,
        ProtoGameStatus.Cancelled => DomainGameStatus.Cancelled,
        _ => throw new ArgumentOutOfRangeException(nameof(proto), proto, "Unspecified game status.")
    };

    public static ProtoGameStatus ToProto(this DomainGameStatus domain) => domain switch
    {
        DomainGameStatus.Scheduled => ProtoGameStatus.Scheduled,
        DomainGameStatus.Postponed => ProtoGameStatus.Postponed,
        DomainGameStatus.Cancelled => ProtoGameStatus.Cancelled,
        _ => ProtoGameStatus.Unspecified
    };

    // ── Persistence model → proto ScheduledGame ───────────────────────────────
    public static ScheduledGame ToProto(
        this SeasonService.Infrastructure.Persistence.PersistenceModels.ScheduledGamePersistenceModel m)
    {
        if (!System.Enum.IsDefined(typeof(DomainGameType), m.GameType))
            throw new InvalidOperationException(
                $"Scheduled game {m.Id} has unrecognised GameType value {m.GameType} in the database.");

        if (!System.Enum.IsDefined(typeof(DomainGameStatus), m.Status))
            throw new InvalidOperationException(
                $"Scheduled game {m.Id} has unrecognised Status value {m.Status} in the database.");

        return new()
        {
            ScheduledGameId = m.Id.ToString(),
            LeagueId        = m.LeagueId.ToString(),
            Year            = m.Year,
            HomeTeamId      = m.HomeTeamId.ToString(),
            AwayTeamId      = m.AwayTeamId.ToString(),
            StadiumId       = m.StadiumId.ToString(),
            ScheduledAt     = m.ScheduledAt.ToTimestamp(),
            GameType        = ((DomainGameType)m.GameType).ToProto(),
            Status          = ((DomainGameStatus)m.Status).ToProto()
        };
    }

    // ── Persistence model → proto TeamSeason ─────────────────────────────────
    public static TeamSeason ToProto(
        this SeasonService.Infrastructure.Persistence.PersistenceModels.TeamSeasonPersistenceModel m) =>
        new()
        {
            TeamId      = m.TeamId.ToString(),
            LeagueId    = m.LeagueId.ToString(),
            Year        = m.Year,
            DivisionId  = m.DivisionId.ToString(),
            ConferenceId = m.ConferenceId.ToString()
        };
}
