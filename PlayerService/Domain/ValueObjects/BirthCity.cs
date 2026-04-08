namespace PlayerService.Domain.ValueObjects;

/// <summary>
/// A player's place of birth. <see cref="City"/> and <see cref="Country"/> are required;
/// <see cref="Region"/> (state/province) is optional.
/// </summary>
public record BirthCity
{
    public const int MaxLength = 128;

    public BirthCity(string city, string country, string? region = null)
    {
        if (string.IsNullOrWhiteSpace(city))
            throw new DomainException("Birth city must not be empty.");
        if (string.IsNullOrWhiteSpace(country))
            throw new DomainException("Birth country must not be empty.");
        if (city.Length > MaxLength || country.Length > MaxLength)
            throw new DomainException($"Birth city components must not exceed {MaxLength} characters.");
        if (region is { Length: > MaxLength })
            throw new DomainException($"Birth city components must not exceed {MaxLength} characters.");

        City = city.Trim();
        Country = country.Trim();
        Region = string.IsNullOrWhiteSpace(region) ? null : region.Trim();
    }

    public string City { get; }
    public string Country { get; }
    public string? Region { get; }
}
