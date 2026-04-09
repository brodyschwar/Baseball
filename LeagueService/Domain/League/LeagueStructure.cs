using LeagueService.Domain.ValueObjects;

namespace LeagueService.Domain.League;

/// <summary>
/// A versioned snapshot of a league's conference/division arrangement, valid for the
/// half-open interval <c>[EffectiveFrom, EffectiveTo)</c>. All conferences and divisions
/// within a structure share the same temporal coverage — the structure is the single
/// source of truth for "what was the alignment during this period."
///
/// A deactivated structure (<see cref="EffectiveTo"/> set) is historical record only.
/// Restructuring is modeled by deactivating the current structure and creating a new one.
/// Owned by the <see cref="League"/> aggregate; never constructed or mutated outside of it.
/// </summary>
public class LeagueStructure : Entity<LeagueStructureId>
{
    private readonly List<Conference> _conferences;

    internal LeagueStructure(
        LeagueStructureId id,
        DateOnly effectiveFrom,
        DateOnly? effectiveTo,
        IEnumerable<Conference> conferences)
        : base(id)
    {
        if (effectiveTo is { } to && to <= effectiveFrom)
            throw new DomainException(
                "LeagueStructure EffectiveTo must be after EffectiveFrom.");

        EffectiveFrom = effectiveFrom;
        EffectiveTo = effectiveTo;
        _conferences = conferences.ToList();
    }

    public DateOnly EffectiveFrom { get; }
    public DateOnly? EffectiveTo { get; private set; }
    public IReadOnlyList<Conference> Conferences => _conferences.AsReadOnly();

    /// <summary>True when this structure has not been deactivated.</summary>
    public bool IsActive => EffectiveTo is null;

    /// <summary>True when <paramref name="date"/> falls within this structure's lifespan.</summary>
    public bool WasActiveOn(DateOnly date) =>
        EffectiveFrom <= date && (EffectiveTo is null || EffectiveTo > date);

    internal Conference AddConference(ConferenceId id, string name)
    {
        var conference = new Conference(id, name, []);
        _conferences.Add(conference);
        return conference;
    }

    internal Conference? GetConference(ConferenceId id) =>
        _conferences.FirstOrDefault(c => c.Id.Equals(id));

    internal void Deactivate(DateOnly effectiveTo) => EffectiveTo = effectiveTo;
}
