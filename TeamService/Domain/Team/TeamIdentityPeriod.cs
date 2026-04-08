using TeamService.Domain.Enums;
using TeamService.Domain.ValueObjects;

namespace TeamService.Domain.Team;

/// <summary>
/// A half-open interval <c>[EffectiveFrom, EffectiveTo)</c> during which a franchise
/// held a particular identity (city, nickname, abbreviation). The currently-open period
/// has <see cref="EffectiveTo"/> set to <c>null</c>. Future-dated periods are allowed:
/// <see cref="EffectiveTo"/> may be non-null and in the future when a rebrand or
/// relocation has been publicly announced but has not yet taken effect.
///
/// Owned by the <see cref="Team"/> aggregate; the aggregate enforces contiguity,
/// ordering, and the single-open invariant.
/// </summary>
public class TeamIdentityPeriod : Entity<TeamIdentityPeriodId>
{
    public const int MaxNicknameLength = 128;
    public const int MaxCityLength = 128;
    public const int MaxAbbreviationLength = 3;

    public TeamIdentityPeriod(
        TeamIdentityPeriodId id,
        string? city,
        string nickname,
        string abbreviation,
        IdentityChangeReason? changeReason,
        DateOnly effectiveFrom,
        DateOnly? effectiveTo)
        : base(id)
    {
        if (string.IsNullOrWhiteSpace(nickname))
            throw new DomainException("Team nickname must not be empty.");
        if (nickname.Length > MaxNicknameLength)
            throw new DomainException($"Team nickname must not exceed {MaxNicknameLength} characters.");
        if (city is not null && city.Length > MaxCityLength)
            throw new DomainException($"Team city must not exceed {MaxCityLength} characters.");
        if (string.IsNullOrWhiteSpace(abbreviation))
            throw new DomainException("Team abbreviation must not be empty.");
        if (abbreviation.Length > MaxAbbreviationLength)
            throw new DomainException($"Team abbreviation must not exceed {MaxAbbreviationLength} characters.");
        if (effectiveTo is { } to && to < effectiveFrom)
            throw new DomainException("Team identity period EffectiveTo must be on or after EffectiveFrom.");

        City = string.IsNullOrWhiteSpace(city) ? null : city.Trim();
        Nickname = nickname.Trim();
        Abbreviation = abbreviation.Trim().ToUpperInvariant();
        ChangeReason = changeReason;
        EffectiveFrom = effectiveFrom;
        EffectiveTo = effectiveTo;
    }

    /// <summary>The city the franchise represents, or null for clubs without a city prefix.</summary>
    public string? City { get; }

    /// <summary>The team's nickname (e.g. "Red Sox", "Expos", "Angels").</summary>
    public string Nickname { get; }

    /// <summary>Short code, 2–3 characters (e.g. "BOS", "MON", "LAA").</summary>
    public string Abbreviation { get; }

    /// <summary>
    /// Why the identity changed from the previous period. Null on the founding period
    /// (there was no previous identity to change from).
    /// </summary>
    public IdentityChangeReason? ChangeReason { get; }

    public DateOnly EffectiveFrom { get; }
    public DateOnly? EffectiveTo { get; private set; }

    public bool IsOpen => EffectiveTo is null;

    /// <summary>
    /// The full display name: "{City} {Nickname}" or just "{Nickname}" when City is null.
    /// </summary>
    public string FullName => City is null ? Nickname : $"{City} {Nickname}";

    /// <summary>
    /// Returns true if this period was in effect on the given date.
    /// Uses the half-open interval: <c>EffectiveFrom &lt;= date &lt; EffectiveTo</c>.
    /// An open period (EffectiveTo == null) extends indefinitely.
    /// </summary>
    public bool Contains(DateOnly date) =>
        date >= EffectiveFrom && (EffectiveTo is null || date < EffectiveTo);

    internal void Close(DateOnly effectiveTo)
    {
        if (effectiveTo < EffectiveFrom)
            throw new DomainException("Cannot close an identity period before it began.");
        EffectiveTo = effectiveTo;
    }
}
