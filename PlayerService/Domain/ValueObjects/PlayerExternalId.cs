using PlayerService.Domain.Enums;

namespace PlayerService.Domain.ValueObjects;

/// <summary>
/// A reference to a player in an external data source. The combination of
/// <see cref="Source"/> and <see cref="Value"/> is globally unique across all players.
/// </summary>
public record PlayerExternalId
{
    public const int MaxLength = 64;

    public PlayerExternalId(PlayerExternalIdSource source, string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new DomainException("Player external id value must not be empty.");
        if (value.Length > MaxLength)
            throw new DomainException($"Player external id value must not exceed {MaxLength} characters.");

        Source = source;
        Value = value.Trim();
    }

    public PlayerExternalIdSource Source { get; }
    public string Value { get; }
}
