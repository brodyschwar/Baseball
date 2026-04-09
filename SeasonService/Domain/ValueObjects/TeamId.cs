namespace SeasonService.Domain.ValueObjects;

/// <summary>
/// Foreign reference to a Team owned by TeamService.
/// This service stores the raw Guid but never owns the named entity.
/// </summary>
public record struct TeamId(Guid Value)
{
    public static TeamId From(Guid guid) => new(guid);
}
