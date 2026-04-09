namespace StadiumService.Domain.ValueObjects;

public record Location
{
    private Location(string city, string? state, string country)
    {
        if (string.IsNullOrWhiteSpace(city))    throw new DomainException("Location city must not be empty.");
        if (string.IsNullOrWhiteSpace(country)) throw new DomainException("Location country must not be empty.");
        City    = city.Trim();
        Country = country.Trim();
        State   = state?.Trim();
    }

    public static Location WithState(string city, string state, string country)
    {
        if (string.IsNullOrWhiteSpace(state))
            throw new DomainException("Location state must not be empty when provided.");
        return new Location(city, state, country);
    }

    public static Location WithoutState(string city, string country) =>
        new Location(city, null, country);

    public string  City    { get; }
    public string? State   { get; }
    public string  Country { get; }
}
