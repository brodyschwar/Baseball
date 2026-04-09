using ErrorOr;
using LeagueService.Domain.Enums;
using LeagueService.Domain.Events;
using LeagueService.Domain.ValueObjects;

namespace LeagueService.Domain.League;

/// <summary>
/// Aggregate root for a baseball league. Owns league identity (name, abbreviation,
/// external ids) and a versioned history of <see cref="LeagueStructure"/> snapshots,
/// each of which carries the conference/division arrangement for a specific time period.
///
/// Temporal history is modeled at the structure level: each <see cref="LeagueStructure"/>
/// has a single lifespan <c>[EffectiveFrom, EffectiveTo)</c>. Conferences and divisions
/// within a structure share that structure's temporal coverage — they carry no
/// independent date ranges.
///
/// Only one structure may be active (open) at any time. To restructure a league, the
/// current active structure must be deactivated before a new one is added.
///
/// Mutating methods return <see cref="ErrorOr{T}"/> for expected failures
/// (not-found, conflict, validation). Constructor invariant violations throw
/// <see cref="DomainException"/> — those are reachable only via a bug in the factory
/// or the rehydrator, never user input.
/// </summary>
public class League : AggregateRoot<LeagueId>
{
    public const int MaxNameLength = 128;
    public const int MaxAbbreviationLength = 16;
    public const int MaxChildNameLength = 128;

    private readonly List<LeagueStructure> _structures;
    private readonly List<LeagueExternalId> _externalIds;

    private League(
        LeagueId id,
        string name,
        string abbreviation,
        IEnumerable<LeagueStructure> structures,
        IEnumerable<LeagueExternalId> externalIds)
        : base(id)
    {
        Name = name;
        Abbreviation = abbreviation;
        _structures = structures.ToList();
        _externalIds = externalIds.ToList();
    }

    // ── Factory methods ────────────────────────────────────────────────────────

    /// <summary>
    /// Registers a brand-new league with no structures. Raises <see cref="LeagueRegistered"/>.
    /// Abbreviation uniqueness across leagues is enforced by the DB unique index; the
    /// conflict surfaces via <see cref="IUnitOfWork"/> on save.
    /// </summary>
    public static ErrorOr<League> Register(
        string name,
        string abbreviation,
        TimeProvider? timeProvider = null)
    {
        if (string.IsNullOrWhiteSpace(name))
            return LeagueDomainErrors.NameRequired;
        if (name.Length > MaxNameLength)
            return LeagueDomainErrors.NameTooLong;
        if (string.IsNullOrWhiteSpace(abbreviation))
            return LeagueDomainErrors.AbbreviationRequired;
        if (abbreviation.Length > MaxAbbreviationLength)
            return LeagueDomainErrors.AbbreviationTooLong;

        var league = new League(
            LeagueId.New(),
            name.Trim(),
            abbreviation.Trim(),
            structures: [],
            externalIds: []);

        league.Raise(new LeagueRegistered(
            league.Id,
            league.Name,
            league.Abbreviation,
            (timeProvider ?? TimeProvider.System).GetUtcNow()));

        return league;
    }

    /// <summary>
    /// Reconstructs a <see cref="League"/> from persisted state. Does not raise any
    /// domain events. Used by Infrastructure rehydrators; do not call from Application
    /// or Presentation code.
    /// </summary>
    public static League Rehydrate(
        LeagueId id,
        string name,
        string abbreviation,
        IEnumerable<LeagueStructure> structures,
        IEnumerable<LeagueExternalId> externalIds)
    {
        var league = new League(id, name, abbreviation, structures, externalIds);
        league.ClearDomainEvents();
        return league;
    }

    // ── Properties ────────────────────────────────────────────────────────────

    public string Name { get; private set; }
    public string Abbreviation { get; private set; }
    public IReadOnlyList<LeagueStructure> Structures => _structures.AsReadOnly();
    public IReadOnlyList<LeagueExternalId> ExternalIds => _externalIds.AsReadOnly();

    // ── Mutating methods ───────────────────────────────────────────────────────

    /// <summary>
    /// Renames the league. Raises <see cref="LeagueRenamed"/>. Idempotent if the
    /// name is unchanged.
    /// </summary>
    public ErrorOr<Success> Rename(string newName, TimeProvider? timeProvider = null)
    {
        if (string.IsNullOrWhiteSpace(newName))
            return LeagueDomainErrors.NameRequired;
        if (newName.Length > MaxNameLength)
            return LeagueDomainErrors.NameTooLong;

        var trimmed = newName.Trim();
        if (trimmed == Name)
            return Result.Success;

        var oldName = Name;
        Name = trimmed;

        Raise(new LeagueRenamed(
            Id, oldName, Name,
            (timeProvider ?? TimeProvider.System).GetUtcNow()));

        return Result.Success;
    }

    /// <summary>
    /// Adds a new active league structure starting on <paramref name="effectiveFrom"/>.
    /// Only one structure may be open at a time — the current open structure must be
    /// explicitly deactivated via <see cref="DeactivateLeagueStructure"/> before calling
    /// this method. Raises <see cref="LeagueStructureAdded"/>.
    /// </summary>
    public ErrorOr<LeagueStructureId> AddLeagueStructure(
        DateOnly effectiveFrom,
        TimeProvider? timeProvider = null)
    {
        if (_structures.Any(s => s.IsActive))
            return LeagueDomainErrors.OpenStructureAlreadyExists;

        var structure = new LeagueStructure(LeagueStructureId.New(), effectiveFrom, null, []);
        _structures.Add(structure);

        Raise(new LeagueStructureAdded(
            Id, structure.Id, effectiveFrom,
            (timeProvider ?? TimeProvider.System).GetUtcNow()));

        return structure.Id;
    }

    /// <summary>
    /// Deactivates a league structure by setting its <c>EffectiveTo</c> date.
    /// Raises <see cref="LeagueStructureDeactivated"/>.
    /// </summary>
    public ErrorOr<Success> DeactivateLeagueStructure(
        LeagueStructureId structureId,
        DateOnly effectiveTo,
        TimeProvider? timeProvider = null)
    {
        var structure = FindStructure(structureId);
        if (structure is null)
            return LeagueDomainErrors.StructureNotFound(structureId);
        if (!structure.IsActive)
            return LeagueDomainErrors.StructureAlreadyDeactivated(structureId);
        if (effectiveTo <= structure.EffectiveFrom)
            return LeagueDomainErrors.StructureDeactivatedBeforeStart;

        structure.Deactivate(effectiveTo);

        Raise(new LeagueStructureDeactivated(
            Id, structureId, effectiveTo,
            (timeProvider ?? TimeProvider.System).GetUtcNow()));

        return Result.Success;
    }

    /// <summary>
    /// Adds a conference to the specified league structure. The structure must be active.
    /// Returns the new <see cref="ConferenceId"/>. Raises <see cref="ConferenceAdded"/>.
    /// </summary>
    public ErrorOr<ConferenceId> AddConference(
        LeagueStructureId structureId,
        string name,
        TimeProvider? timeProvider = null)
    {
        if (string.IsNullOrWhiteSpace(name))
            return LeagueDomainErrors.ConferenceNameRequired;
        if (name.Length > MaxChildNameLength)
            return LeagueDomainErrors.ConferenceNameTooLong;

        var structure = FindStructure(structureId);
        if (structure is null)
            return LeagueDomainErrors.StructureNotFound(structureId);
        if (!structure.IsActive)
            return LeagueDomainErrors.StructureNotActive(structureId);

        var trimmed = name.Trim();
        if (structure.Conferences.Any(c => c.Name.Equals(trimmed, StringComparison.OrdinalIgnoreCase)))
            return LeagueDomainErrors.ConferenceNameDuplicate(trimmed);

        var conference = structure.AddConference(ConferenceId.New(), trimmed);

        Raise(new ConferenceAdded(
            Id, structureId, conference.Id, conference.Name,
            (timeProvider ?? TimeProvider.System).GetUtcNow()));

        return conference.Id;
    }

    /// <summary>
    /// Adds a division to the specified conference within the specified league structure.
    /// The structure must be active. Returns the new <see cref="DivisionId"/>.
    /// Raises <see cref="DivisionAdded"/>.
    /// </summary>
    public ErrorOr<DivisionId> AddDivision(
        LeagueStructureId structureId,
        ConferenceId conferenceId,
        string name,
        TimeProvider? timeProvider = null)
    {
        if (string.IsNullOrWhiteSpace(name))
            return LeagueDomainErrors.DivisionNameRequired;
        if (name.Length > MaxChildNameLength)
            return LeagueDomainErrors.DivisionNameTooLong;

        var structure = FindStructure(structureId);
        if (structure is null)
            return LeagueDomainErrors.StructureNotFound(structureId);
        if (!structure.IsActive)
            return LeagueDomainErrors.StructureNotActive(structureId);

        var conference = structure.GetConference(conferenceId);
        if (conference is null)
            return LeagueDomainErrors.ConferenceNotFound(conferenceId);

        var trimmed = name.Trim();
        if (conference.Divisions.Any(d => d.Name.Equals(trimmed, StringComparison.OrdinalIgnoreCase)))
            return LeagueDomainErrors.DivisionNameDuplicate(trimmed);

        var division = conference.AddDivision(DivisionId.New(), trimmed);

        Raise(new DivisionAdded(
            Id, structureId, conferenceId, division.Id, division.Name,
            (timeProvider ?? TimeProvider.System).GetUtcNow()));

        return division.Id;
    }

    /// <summary>
    /// Renames a conference, searching across all structures. Raises
    /// <see cref="ConferenceRenamed"/>.
    /// </summary>
    public ErrorOr<Success> RenameConference(
        ConferenceId conferenceId,
        string newName,
        TimeProvider? timeProvider = null)
    {
        if (string.IsNullOrWhiteSpace(newName))
            return LeagueDomainErrors.ConferenceNameRequired;
        if (newName.Length > MaxChildNameLength)
            return LeagueDomainErrors.ConferenceNameTooLong;

        var (structure, conference) = FindConference(conferenceId);
        if (conference is null)
            return LeagueDomainErrors.ConferenceNotFound(conferenceId);

        var trimmed = newName.Trim();
        var oldName = conference.Name;
        conference.Rename(trimmed);

        Raise(new ConferenceRenamed(
            Id, structure!.Id, conferenceId, oldName, trimmed,
            (timeProvider ?? TimeProvider.System).GetUtcNow()));

        return Result.Success;
    }

    /// <summary>
    /// Renames a division, searching across all structures and conferences. Raises
    /// <see cref="DivisionRenamed"/>.
    /// </summary>
    public ErrorOr<Success> RenameDivision(
        DivisionId divisionId,
        string newName,
        TimeProvider? timeProvider = null)
    {
        if (string.IsNullOrWhiteSpace(newName))
            return LeagueDomainErrors.DivisionNameRequired;
        if (newName.Length > MaxChildNameLength)
            return LeagueDomainErrors.DivisionNameTooLong;

        var (structure, conference, division) = FindDivision(divisionId);
        if (division is null)
            return LeagueDomainErrors.DivisionNotFound(divisionId);

        var trimmed = newName.Trim();
        var oldName = division.Name;
        division.Rename(trimmed);

        Raise(new DivisionRenamed(
            Id, structure!.Id, conference!.Id, divisionId, oldName, trimmed,
            (timeProvider ?? TimeProvider.System).GetUtcNow()));

        return Result.Success;
    }

    /// <summary>
    /// Assigns an external identifier from a known source. Idempotent against an exact
    /// <c>(Source, Value)</c> match on this league. Returns a conflict error if a
    /// different value is already assigned for the same source. Cross-league uniqueness
    /// is enforced at the DB level by a unique index on <c>(source, value)</c>.
    /// </summary>
    public ErrorOr<Success> AssignExternalId(
        LeagueExternalIdSource source,
        string value,
        TimeProvider? timeProvider = null)
    {
        if (string.IsNullOrWhiteSpace(value))
            return LeagueDomainErrors.ExternalIdValueRequired;

        var trimmed = value.Trim();

        if (_externalIds.Any(e => e.Source == source && e.Value == trimmed))
            return Result.Success; // idempotent

        if (_externalIds.Any(e => e.Source == source))
            return LeagueDomainErrors.ExternalIdSourceTaken(source);

        _externalIds.Add(new LeagueExternalId(source, trimmed));

        Raise(new LeagueExternalIdAssigned(
            Id, source, trimmed,
            (timeProvider ?? TimeProvider.System).GetUtcNow()));

        return Result.Success;
    }

    /// <summary>
    /// Removes the external id for the given source. Returns <see cref="Error.NotFound"/>
    /// if no external id from <paramref name="source"/> is assigned.
    /// Raises <see cref="LeagueExternalIdRemoved"/>.
    /// </summary>
    public ErrorOr<Success> RemoveExternalId(
        LeagueExternalIdSource source,
        TimeProvider? timeProvider = null)
    {
        var existing = _externalIds.FirstOrDefault(e => e.Source == source);
        if (existing is null)
            return LeagueDomainErrors.ExternalIdNotFound(source);

        _externalIds.Remove(existing);

        Raise(new LeagueExternalIdRemoved(
            Id, source,
            (timeProvider ?? TimeProvider.System).GetUtcNow()));

        return Result.Success;
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private LeagueStructure? FindStructure(LeagueStructureId id) =>
        _structures.FirstOrDefault(s => s.Id.Equals(id));

    private (LeagueStructure? structure, Conference? conference) FindConference(ConferenceId id)
    {
        foreach (var structure in _structures)
        {
            var conference = structure.GetConference(id);
            if (conference is not null)
                return (structure, conference);
        }
        return (null, null);
    }

    private (LeagueStructure? structure, Conference? conference, Division? division) FindDivision(DivisionId id)
    {
        foreach (var structure in _structures)
        {
            foreach (var conference in structure.Conferences)
            {
                var division = conference.GetDivision(id);
                if (division is not null)
                    return (structure, conference, division);
            }
        }
        return (null, null, null);
    }
}
