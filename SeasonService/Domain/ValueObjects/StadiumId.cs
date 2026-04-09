namespace SeasonService.Domain.ValueObjects;

/// <summary>
/// Foreign reference to a Stadium owned by StadiumService.
/// This service stores the raw Guid but never owns the named entity.
/// </summary>
public record struct StadiumId(Guid Value)
{
    public static StadiumId From(Guid guid) => new(guid);
}
