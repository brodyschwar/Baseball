using TeamService.Domain.ValueObjects;

namespace TeamService.Domain.Team;

/// <summary>
/// An alternate name, abbreviation, or historical form used to refer to a franchise.
/// Aliases are global to the aggregate — "Montreal Expos", "Expos", and "Washington
/// Nationals" all live on the same <see cref="Team"/> aggregate. This lets ingestion
/// pipelines resolve feed names like "MON" to the canonical <see cref="TeamId"/>
/// regardless of which era the feed covers.
///
/// Owned by the <see cref="Team"/> aggregate; never constructed or mutated outside of it.
/// </summary>
public class TeamAlias : Entity<TeamAliasId>
{
    public const int MaxLength = 256;

    public TeamAlias(
        TeamAliasId id,
        string value,
        string? source,
        bool isPrimary)
        : base(id)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new DomainException("Team alias value must not be empty.");
        if (value.Length > MaxLength)
            throw new DomainException($"Team alias value must not exceed {MaxLength} characters.");

        Value = value.Trim();
        NormalizedValue = NameNormalization.Normalize(Value);
        if (NormalizedValue.Length == 0)
            throw new DomainException("Team alias value must contain at least one alphanumeric character.");

        Source = string.IsNullOrWhiteSpace(source) ? null : source!.Trim();
        IsPrimary = isPrimary;
    }

    /// <summary>The alias as originally provided (preserves casing and original form).</summary>
    public string Value { get; private set; }

    /// <summary>Lowercased, accent-stripped form used for uniqueness and fuzzy matching.</summary>
    public string NormalizedValue { get; private set; }

    /// <summary>Optional, informational record of who supplied this alias (e.g. "retrosheet", "manual").</summary>
    public string? Source { get; }

    /// <summary>
    /// True for the canonical alias derived from the team's current full name.
    /// Exactly one alias per team is primary at any time. Maintained by the aggregate.
    /// </summary>
    public bool IsPrimary { get; private set; }

    public void Demote() => IsPrimary = false;
    public void Promote() => IsPrimary = true;

    /// <summary>
    /// Rewrites the alias value in-place. Used by the aggregate when the primary alias
    /// must be updated to reflect a new full name after a <c>ChangeTeamIdentity</c>.
    /// </summary>
    internal void RewriteValue(string newValue)
    {
        if (string.IsNullOrWhiteSpace(newValue))
            throw new DomainException("Team alias value must not be empty.");
        if (newValue.Length > MaxLength)
            throw new DomainException($"Team alias value must not exceed {MaxLength} characters.");

        Value = newValue.Trim();
        NormalizedValue = NameNormalization.Normalize(Value);
        if (NormalizedValue.Length == 0)
            throw new DomainException("Team alias value must contain at least one alphanumeric character.");
    }
}
