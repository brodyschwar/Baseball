using ErrorOr;
using StadiumService.Domain.Enums;
using StadiumService.Domain.Events;
using StadiumService.Domain.ValueObjects;

namespace StadiumService.Domain.Stadium;

/// <summary>
/// Aggregate root for a baseball stadium. Owns the physical identity and operational
/// lifecycle of a ballpark — location, structure, and the temporal history of its
/// physical attributes.
///
/// Mutating methods return <see cref="ErrorOr{T}"/> for expected failures (conflict,
/// validation). Constructor invariant violations throw <see cref="DomainException"/> —
/// those are reachable only via a bug in the factory or rehydrator, never user input.
///
/// Immutable attributes (set once at <see cref="Register"/> and never changed):
///   Location, OpenedOn, Orientation, Elevation.
///
/// Temporally-tracked attributes (managed via <see cref="RecordAttributeChange"/>):
///   PlayingSurface, RoofType, Capacity, Dimensions.
///   Each change opens a new <see cref="StadiumAttributesPeriod"/>, preserving history.
///   Use <see cref="GetAttributesOn"/> for point-in-time queries.
///
/// Mutable non-temporal attributes (changed via <see cref="Rename"/>):
///   Name — naming-rights changes are frequent and do not warrant a period audit trail.
///
/// Lifecycle attribute (changed via <see cref="Close"/>):
///   ClosedOn — null means still active.
/// </summary>
public class Stadium : AggregateRoot<StadiumId>
{
    private readonly List<StadiumAttributesPeriod> _attributePeriods;
    private readonly List<StadiumExternalId> _externalIds;

    private Stadium(
        StadiumId id,
        string name,
        Location location,
        DateOnly openedOn,
        DateOnly? closedOn,
        StadiumOrientation orientation,
        int elevation,
        IEnumerable<StadiumAttributesPeriod> attributePeriods,
        IEnumerable<StadiumExternalId> externalIds)
        : base(id)
    {
        Name              = name;
        Location          = location;
        OpenedOn          = openedOn;
        ClosedOn          = closedOn;
        Orientation       = orientation;
        Elevation         = elevation;
        _attributePeriods = attributePeriods.ToList();
        _externalIds      = externalIds.ToList();

        ValidateInvariants();
    }

    // ── Factories ─────────────────────────────────────────────────────────────

    /// <summary>
    /// Registers a brand-new stadium. Validates required attributes and seeds the first
    /// <see cref="StadiumAttributesPeriod"/> effective from <paramref name="openedOn"/>.
    /// Raises <see cref="StadiumRegistered"/> with the full initial snapshot.
    /// </summary>
    public static ErrorOr<Stadium> Register(
        string name,
        Location location,
        DateOnly openedOn,
        StadiumOrientation orientation,
        int elevation,
        PlayingSurfaceType playingSurface,
        RoofType roofType,
        int? capacity = null,
        FieldDimensions? dimensions = null,
        IEnumerable<StadiumExternalId>? initialExternalIds = null,
        TimeProvider? timeProvider = null)
    {
        if (string.IsNullOrWhiteSpace(name))
            return StadiumDomainErrors.NameCannotBeEmpty;
        if (name.Length > 200)
            return StadiumDomainErrors.NameTooLong;
        if (elevation < -1400 || elevation > 15000)
            return StadiumDomainErrors.ElevationOutOfRange;
        if (capacity.HasValue && capacity.Value <= 0)
            return StadiumDomainErrors.CapacityMustBePositive;

        var seedIds = (initialExternalIds ?? Array.Empty<StadiumExternalId>()).ToList();
        EnsureNoDuplicateExternalIdSources(seedIds);

        var initialPeriod = new StadiumAttributesPeriod(
            StadiumAttributesPeriodId.New(),
            playingSurface,
            roofType,
            capacity,
            dimensions,
            openedOn,
            effectiveTo: null);

        var stadium = new Stadium(
            StadiumId.New(),
            name.Trim(),
            location,
            openedOn,
            closedOn: null,
            orientation,
            elevation,
            new[] { initialPeriod },
            seedIds);

        stadium.Raise(new StadiumRegistered(
            stadium.Id,
            stadium.Name,
            stadium.Location,
            stadium.OpenedOn,
            roofType,
            orientation,
            playingSurface,
            elevation,
            capacity,
            dimensions,
            seedIds.AsReadOnly(),
            (timeProvider ?? TimeProvider.System).GetUtcNow()));

        return stadium;
    }

    /// <summary>
    /// Reconstructs a <see cref="Stadium"/> from persisted state (full period collection).
    /// Does not raise any domain events. Used by Infrastructure rehydrators only.
    /// </summary>
    public static Stadium Rehydrate(
        StadiumId id,
        string name,
        Location location,
        DateOnly openedOn,
        DateOnly? closedOn,
        StadiumOrientation orientation,
        int elevation,
        IEnumerable<StadiumAttributesPeriod> attributePeriods,
        IEnumerable<StadiumExternalId> externalIds)
    {
        var stadium = new Stadium(id, name, location, openedOn, closedOn, orientation, elevation,
            attributePeriods, externalIds);
        stadium.ClearDomainEvents();
        return stadium;
    }

    /// <summary>
    /// Backward-compatible rehydrate used by the Infrastructure layer until it is migrated
    /// to the <see cref="StadiumAttributesPeriod"/> table. Creates a single open period
    /// from the flat persistence columns.
    /// </summary>
    public static Stadium Rehydrate(
        StadiumId id,
        string name,
        Location location,
        DateOnly openedOn,
        DateOnly? closedOn,
        RoofType roofType,
        StadiumOrientation orientation,
        PlayingSurfaceType playingSurface,
        int elevation,
        int? capacity,
        FieldDimensions? dimensions,
        IEnumerable<StadiumExternalId> externalIds)
    {
        var period = new StadiumAttributesPeriod(
            StadiumAttributesPeriodId.New(),
            playingSurface,
            roofType,
            capacity,
            dimensions,
            openedOn,
            effectiveTo: null);

        return Rehydrate(id, name, location, openedOn, closedOn, orientation, elevation,
            new[] { period }, externalIds);
    }

    // ── Properties ────────────────────────────────────────────────────────────

    /// <summary>Current marketing/operational name. Changed via <see cref="Rename"/>.</summary>
    public string Name { get; private set; }

    /// <summary>Physical location. Immutable after registration.</summary>
    public Location Location { get; }

    /// <summary>Date the stadium first opened for play. Immutable after registration.</summary>
    public DateOnly OpenedOn { get; }

    /// <summary>
    /// Date the stadium permanently closed; null means still active.
    /// Set by <see cref="Close"/>; uses half-open interval semantics <c>[OpenedOn, ClosedOn)</c>.
    /// </summary>
    public DateOnly? ClosedOn { get; private set; }

    /// <summary>Compass direction a batter faces at home plate. Immutable after registration.</summary>
    public StadiumOrientation Orientation { get; }

    /// <summary>
    /// Elevation in feet above sea level. Immutable after registration.
    /// The most load-bearing park-factor input (Coors Field at 5,280 ft vs. sea level parks).
    /// </summary>
    public int Elevation { get; }

    /// <summary>Full temporal history of physical attributes, ordered by effective date.</summary>
    public IReadOnlyList<StadiumAttributesPeriod> AttributePeriods => _attributePeriods.AsReadOnly();

    public IReadOnlyList<StadiumExternalId> ExternalIds => _externalIds.AsReadOnly();

    /// <summary>True if the stadium has no <see cref="ClosedOn"/> date.</summary>
    public bool IsActive => ClosedOn is null;

    // ── Current-period convenience properties ─────────────────────────────────
    // These delegate to the open period and allow infrastructure code that predates
    // the period model to compile unchanged until it is explicitly migrated.

    /// <summary>The currently-open attribute period.</summary>
    public StadiumAttributesPeriod CurrentAttributes => _attributePeriods.Single(p => p.IsOpen);

    /// <summary>Playing surface from the current attribute period.</summary>
    public PlayingSurfaceType PlayingSurface => CurrentAttributes.PlayingSurface;

    /// <summary>Roof type from the current attribute period.</summary>
    public RoofType RoofType => CurrentAttributes.RoofType;

    /// <summary>Seating capacity from the current attribute period. Nullable.</summary>
    public int? Capacity => CurrentAttributes.Capacity;

    /// <summary>Outfield dimensions from the current attribute period. Nullable.</summary>
    public FieldDimensions? Dimensions => CurrentAttributes.Dimensions;

    // ── Behaviour ─────────────────────────────────────────────────────────────

    /// <summary>
    /// Renames the stadium. If the name is unchanged, returns success without raising an event.
    /// Name changes are not tracked as attribute periods — they are a simple mutable field.
    /// </summary>
    public ErrorOr<Success> Rename(string name, TimeProvider? timeProvider = null)
    {
        if (string.IsNullOrWhiteSpace(name))
            return StadiumDomainErrors.NameCannotBeEmpty;
        if (name.Length > 200)
            return StadiumDomainErrors.NameTooLong;

        var trimmed = name.Trim();
        if (trimmed == Name)
            return Result.Success;

        var oldName = Name;
        Name = trimmed;

        // StadiumAttributesUpdated is retained for backward compatibility with downstream
        // consumers that subscribed to name-change events before the period model existed.
        Raise(new StadiumAttributesUpdated(
            Id,
            oldName,         Name,
            PlayingSurface,  PlayingSurface,
            Capacity,        Capacity,
            Dimensions,      Dimensions,
            (timeProvider ?? TimeProvider.System).GetUtcNow()));

        return Result.Success;
    }

    /// <summary>
    /// Records a change to the stadium's physical attributes by closing the current open
    /// period and opening a new one effective from <paramref name="effectiveFrom"/>.
    /// All four attributes must be supplied as a complete snapshot — there is no partial update.
    /// Raises <see cref="StadiumAttributesPeriodOpened"/>.
    /// </summary>
    public ErrorOr<Success> RecordAttributeChange(
        DateOnly effectiveFrom,
        PlayingSurfaceType playingSurface,
        RoofType roofType,
        int? capacity,
        FieldDimensions? dimensions,
        TimeProvider? timeProvider = null)
    {
        if (capacity.HasValue && capacity.Value <= 0)
            return StadiumDomainErrors.CapacityMustBePositive;

        var openPeriod = CurrentAttributes;

        if (effectiveFrom <= openPeriod.EffectiveFrom)
            return StadiumDomainErrors.AttributePeriodEffectiveDateTooEarly;
        if (effectiveFrom < OpenedOn)
            return StadiumDomainErrors.AttributePeriodEffectiveDateBeforeOpen;
        if (ClosedOn.HasValue && effectiveFrom >= ClosedOn.Value)
            return StadiumDomainErrors.AttributePeriodEffectiveDateAfterClose;

        openPeriod.Close(effectiveFrom);

        var newPeriod = new StadiumAttributesPeriod(
            StadiumAttributesPeriodId.New(),
            playingSurface,
            roofType,
            capacity,
            dimensions,
            effectiveFrom,
            effectiveTo: null);

        _attributePeriods.Add(newPeriod);

        Raise(new StadiumAttributesPeriodOpened(
            Id,
            newPeriod.Id,
            effectiveFrom,
            PreviousPeriodClosedAt: openPeriod.EffectiveTo,
            playingSurface,
            roofType,
            capacity,
            dimensions,
            (timeProvider ?? TimeProvider.System).GetUtcNow()));

        return Result.Success;
    }

    /// <summary>
    /// Returns the attribute period that was active on <paramref name="date"/>, or
    /// <c>null</c> if no period covers that date.
    /// </summary>
    public StadiumAttributesPeriod? GetAttributesOn(DateOnly date) =>
        _attributePeriods.FirstOrDefault(p => p.Contains(date));

    /// <summary>
    /// Permanently closes the stadium. Uses half-open interval semantics:
    /// a game scheduled on <paramref name="closedOn"/> is considered outside the
    /// operational period (<c>[OpenedOn, ClosedOn)</c> means ClosedOn is the first
    /// day the stadium is no longer active).
    /// </summary>
    public ErrorOr<Success> Close(DateOnly closedOn, TimeProvider? timeProvider = null)
    {
        if (ClosedOn.HasValue)
            return StadiumDomainErrors.AlreadyClosed;
        if (closedOn <= OpenedOn)
            return StadiumDomainErrors.ClosingDateNotAfterOpeningDate;

        ClosedOn = closedOn;
        Raise(new StadiumClosed(Id, closedOn, OpenedOn, (timeProvider ?? TimeProvider.System).GetUtcNow()));
        return Result.Success;
    }

    /// <summary>
    /// Assigns an external identifier from a known source. Idempotent if the exact
    /// <c>(Source, Value)</c> pair already exists on this stadium. Returns a conflict
    /// error if a different value already exists for the same source.
    /// Cross-stadium uniqueness is enforced at the persistence boundary by a unique index.
    /// </summary>
    public ErrorOr<Success> AssignExternalId(StadiumExternalId externalId, TimeProvider? timeProvider = null)
    {
        if (_externalIds.Any(e => e.Source == externalId.Source && e.Value == externalId.Value))
            return Result.Success; // idempotent

        if (_externalIds.Any(e => e.Source == externalId.Source))
            return StadiumDomainErrors.ExternalIdSourceAlreadyAssigned(externalId.Source);

        _externalIds.Add(externalId);
        Raise(new StadiumExternalIdAssigned(
            Id, externalId.Source, externalId.Value,
            (timeProvider ?? TimeProvider.System).GetUtcNow()));
        return Result.Success;
    }

    /// <summary>
    /// Removes the external id for the given source. Idempotent if the source is not
    /// currently assigned.
    /// </summary>
    public ErrorOr<Success> RemoveExternalId(StadiumExternalIdSource source, TimeProvider? timeProvider = null)
    {
        var existing = _externalIds.FirstOrDefault(e => e.Source == source);
        if (existing is null) return Result.Success; // idempotent

        _externalIds.Remove(existing);
        Raise(new StadiumExternalIdRemoved(
            Id, existing.Source, existing.Value,
            (timeProvider ?? TimeProvider.System).GetUtcNow()));
        return Result.Success;
    }

    /// <summary>
    /// Returns true if the stadium was active on the given date.
    /// Active means: <c>OpenedOn &lt;= date AND (ClosedOn IS NULL OR ClosedOn &gt; date)</c>.
    /// Uses half-open interval — a stadium closed on date X is NOT active on date X.
    /// </summary>
    public bool WasActiveOn(DateOnly date) =>
        OpenedOn <= date && (ClosedOn is null || ClosedOn.Value > date);

    // ── Invariants ────────────────────────────────────────────────────────────

    private void ValidateInvariants()
    {
        if (string.IsNullOrWhiteSpace(Name))
            throw new DomainException("Stadium name must not be empty.");
        if (Elevation < -1400 || Elevation > 15000)
            throw new DomainException("Stadium elevation must be between -1400 and 15000 feet above sea level.");
        if (ClosedOn.HasValue && ClosedOn.Value <= OpenedOn)
            throw new DomainException("Stadium closing date must be strictly after the opening date.");
        if (_attributePeriods.Count == 0)
            throw new DomainException("Stadium must have at least one attribute period.");
        if (_attributePeriods.Count(p => p.IsOpen) != 1)
            throw new DomainException("Stadium must have exactly one open attribute period.");

        EnsureNoDuplicateExternalIdSources(_externalIds);
    }

    private static void EnsureNoDuplicateExternalIdSources(IReadOnlyCollection<StadiumExternalId> ids)
    {
        var duplicate = ids.GroupBy(e => e.Source).FirstOrDefault(g => g.Count() > 1);
        if (duplicate is not null)
            throw new DomainException(
                $"Stadium has multiple external ids from source {duplicate.Key}; only one is allowed per source.");
    }
}
