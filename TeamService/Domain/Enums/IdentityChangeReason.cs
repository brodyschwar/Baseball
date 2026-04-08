namespace TeamService.Domain.Enums;

/// <summary>
/// The reason a franchise's identity changed. Informational only — does not affect any
/// invariant. Helps downstream consumers and humans understand <em>why</em> an identity
/// changed, not just what changed. Also supports franchise-continuity logic:
/// <see cref="Relocation"/> is a much stronger signal that historical stats should be
/// attributed to the same franchise thread than <see cref="Rebrand"/>.
/// </summary>
public enum IdentityChangeReason
{
    /// <summary>The franchise moved to a different city (e.g. Montreal Expos → Washington Nationals).</summary>
    Relocation = 1,

    /// <summary>Same city, new name or abbreviation (e.g. California Angels → Anaheim Angels).</summary>
    Rebrand = 2,
}
