namespace SeasonService.Domain.ValueObjects;

/// <summary>
/// Foreign reference to a Conference owned by LeagueService.
/// Stored on TeamSeason for query convenience; derived from DivisionId at write time.
/// </summary>
public record struct ConferenceId(Guid Value)
{
    public static ConferenceId From(Guid guid) => new(guid);
}
