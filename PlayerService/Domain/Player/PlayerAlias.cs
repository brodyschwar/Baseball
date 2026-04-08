using PlayerService.Domain.ValueObjects;

namespace PlayerService.Domain.Player;

/// <summary>
/// An alternate spelling, nickname, or native-script form of a player's name. Aliases
/// feed name-resolution queries used by ingestion pipelines to canonicalize feed names
/// to a <see cref="PlayerId"/>. Owned by the <see cref="Player"/> aggregate; never
/// constructed or mutated outside of it.
/// </summary>
public class PlayerAlias : Entity<PlayerAliasId>
{
    public const int MaxLength = 256;

    internal PlayerAlias(
        PlayerAliasId id,
        string value,
        string? source,
        bool isPrimary)
        : base(id)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new DomainException("Player alias value must not be empty.");
        if (value.Length > MaxLength)
            throw new DomainException($"Player alias value must not exceed {MaxLength} characters.");

        Value = value.Trim();
        NormalizedValue = NameNormalization.Normalize(Value);
        if (NormalizedValue.Length == 0)
            throw new DomainException("Player alias value must contain at least one alphanumeric character.");

        Source = string.IsNullOrWhiteSpace(source) ? null : source!.Trim();
        IsPrimary = isPrimary;
    }

    /// <summary>The alias as originally provided (preserves casing, accents, native script).</summary>
    public string Value { get; private set; }

    /// <summary>Lowercased, accent-stripped form used for uniqueness and fuzzy matching.</summary>
    public string NormalizedValue { get; private set; }

    /// <summary>Optional, informational record of who supplied this alias.</summary>
    public string? Source { get; }

    /// <summary>
    /// True for the canonical alias derived from the player's <see cref="FullName"/>.
    /// Exactly one alias per player is primary at any time. Maintained by the aggregate.
    /// </summary>
    public bool IsPrimary { get; private set; }

    internal void Demote() => IsPrimary = false;
    internal void Promote() => IsPrimary = true;

    internal void RewriteValue(string newValue)
    {
        if (string.IsNullOrWhiteSpace(newValue))
            throw new DomainException("Player alias value must not be empty.");
        if (newValue.Length > MaxLength)
            throw new DomainException($"Player alias value must not exceed {MaxLength} characters.");

        Value = newValue.Trim();
        NormalizedValue = NameNormalization.Normalize(Value);
        if (NormalizedValue.Length == 0)
            throw new DomainException("Player alias value must contain at least one alphanumeric character.");
    }
}
