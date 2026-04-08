namespace StadiumService.Domain.ValueObjects;

/// <summary>
/// Physical location of a stadium. Immutable after registration.
/// <see cref="Country"/> is required because this service tracks stadiums across
/// multiple leagues including NPB and KBO. <see cref="State"/> is optional to
/// accommodate international venues where a state/province equivalent may not apply.
/// </summary>
public record Location
{
    public Location(string city, string country, string? state = null)
    {
        if (string.IsNullOrWhiteSpace(city))
            throw new DomainException("Location city must not be empty.");
        if (string.IsNullOrWhiteSpace(country))
            throw new DomainException("Location country must not be empty.");

        City    = city.Trim();
        Country = country.Trim();
        State   = state?.Trim();
    }

    /// <summary>City name, e.g. "Denver", "San Francisco", "Tokyo".</summary>
    public string City { get; }

    /// <summary>State or province; null for international venues where not meaningful.</summary>
    public string? State { get; }

    /// <summary>Country, e.g. "USA", "Japan", "South Korea".</summary>
    public string Country { get; }
}
