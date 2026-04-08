using TeamService.Domain.Enums;

namespace TeamService.Domain.ValueObjects;

/// <summary>
/// A reference to a team in an external data source. The combination of
/// <see cref="Source"/> and <see cref="Value"/> is globally unique across all teams.
/// </summary>
public record TeamExternalId
{
    public const int MaxLength = 64;

    public TeamExternalId(TeamExternalIdSource source, string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new DomainException("Team external id value must not be empty.");
        if (value.Length > MaxLength)
            throw new DomainException($"Team external id value must not exceed {MaxLength} characters.");

        Source = source;
        Value = value.Trim();
    }

    public TeamExternalIdSource Source { get; }
    public string Value { get; }
}
