namespace SeasonService.Domain.ValueObjects;

/// <summary>
/// Foreign reference to a League owned by LeagueService.
/// This service stores the raw Guid but never owns the named entity.
/// </summary>
public record struct LeagueId(Guid Value)
{
    public static LeagueId From(Guid guid) => new(guid);
}
