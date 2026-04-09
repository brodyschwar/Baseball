namespace SeasonService.Domain.ValueObjects;

/// <summary>
/// Foreign reference to a Division owned by LeagueService.
/// This service stores the raw Guid but never owns the named entity.
/// </summary>
public record struct DivisionId(Guid Value)
{
    public static DivisionId From(Guid guid) => new(guid);
}
