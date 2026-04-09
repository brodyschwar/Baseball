using LeagueService.Domain.Enums;

namespace LeagueService.Domain.ValueObjects;

/// <summary>
/// A reference to a league in an external data source. The combination of
/// <see cref="Source"/> and <see cref="Value"/> is globally unique across all leagues.
/// </summary>
public record LeagueExternalId
{
    public const int MaxLength = 64;

    public LeagueExternalId(LeagueExternalIdSource source, string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new DomainException("League external id value must not be empty.");
        if (value.Length > MaxLength)
            throw new DomainException($"League external id value must not exceed {MaxLength} characters.");

        Source = source;
        Value = value.Trim();
    }

    public LeagueExternalIdSource Source { get; }
    public string Value { get; }
}
