using ErrorOr;
using StadiumService.Domain.Enums;
using StadiumService.Domain.Events;
using StadiumService.Domain.ValueObjects;

namespace StadiumService.Domain.Stadium;

/// <summary>
/// Aggregate root for a baseball stadium. Owns the physical identity and operational
/// lifecycle of a ballpark — location, structure, playing surface, dimensions, and the
/// external IDs that ingestion pipelines use to canonicalize to our internal
/// <see cref="StadiumId"/>.
///
/// Mutating methods return <see cref="ErrorOr{T}"/> for expected failures (conflict,
/// validation). Constructor invariant violations throw <see cref="DomainException"/> —
/// those are reachable only via a bug in the factory or rehydrator, never user input.
///
/// Immutable attributes (set once at <see cref="Register"/> and never changed):
///   Location, OpenedOn, Type, Orientation, Elevation.
///
/// Mutable attributes (changed via <see cref="UpdateAttributes"/>):
///   Name, PlayingSurface, Capacity, Dimensions.
///
/// Lifecycle attribute (changed via <see cref="Close"/>):
///   ClosedOn — null means still active.
/// </summary>
public class Stadium : AggregateRoot<StadiumId>
{
    private readonly List<StadiumExternalId> _externalIds;

    private Stadium(
        StadiumId id,
        string name,
        Location location,
        DateOnly openedOn,
        DateOnly? closedOn,
        StadiumType type,
        StadiumOrientation orientation,
        PlayingSurfaceType playingSurface,
        int elevation,
        int? capacity,
        FieldDimensions? dimensions,
        IEnumerable<StadiumExternalId> externalIds)
        : base(id)
    {
        Name          = name;
        Location      = location;
        OpenedOn      = openedOn;
        ClosedOn      = closedOn;
        Type          = type;
        Orientation   = orientation;
        PlayingSurface = playingSurface;
        Elevation     = elevation;
        Capacity      = capacity;
        Dimensions    = dimensions;
        _externalIds  = externalIds.ToList();

        ValidateInvariants();
    }

    // ── Factories ─────────────────────────────────────────────────────────────

    /// <summary>
    /// Registers a brand-new stadium. Validates required attributes and raises
    /// <see cref="StadiumRegistered"/> with the full initial snapshot.
    /// </summary>
    public static ErrorOr<Stadium> Register(
        string name,
        Location location,
        DateOnly openedOn,
        StadiumType type,
        StadiumOrientation orientation,
        PlayingSurfaceType playingSurface,
        int elevation,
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

        var stadium = new Stadium(
            StadiumId.New(),
            name.Trim(),
            location,
            openedOn,
            closedOn: null,
            type,
            orientation,
            playingSurface,
            elevation,
            capacity,
            dimensions,
            seedIds);

        stadium.Raise(new StadiumRegistered(
            stadium.Id,
            stadium.Name,
            stadium.Location,
            stadium.OpenedOn,
            stadium.Type,
            stadium.Orientation,
            stadium.PlayingSurface,
            stadium.Elevation,
            stadium.Capacity,
            stadium.Dimensions,
            seedIds.AsReadOnly(),
            (timeProvider ?? TimeProvider.System).GetUtcNow()));

        return stadium;
    }

    /// <summary>
    /// Reconstructs a <see cref="Stadium"/> from persisted state. Does not raise any
    /// domain events. Used by Infrastructure rehydrators only.
    /// </summary>
    public static Stadium Rehydrate(
        StadiumId id,
        string name,
        Location location,
        DateOnly openedOn,
        DateOnly? closedOn,
        StadiumType type,
        StadiumOrientation orientation,
        PlayingSurfaceType playingSurface,
        int elevation,
        int? capacity,
        FieldDimensions? dimensions,
        IEnumerable<StadiumExternalId> externalIds)
    {
        var stadium = new Stadium(
            id, name, location, openedOn, closedOn, type, orientation,
            playingSurface, elevation, capacity, dimensions, externalIds);
        stadium.ClearDomainEvents();
        return stadium;
    }

    // ── Properties ────────────────────────────────────────────────────────────

    /// <summary>Current marketing/operational name. Mutable.</summary>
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

    /// <summary>Roof structure. Immutable after registration.</summary>
    public StadiumType Type { get; }

    /// <summary>Compass direction a batter faces at home plate. Immutable after registration.</summary>
    public StadiumOrientation Orientation { get; }

    /// <summary>Playing surface type. Mutable.</summary>
    public PlayingSurfaceType PlayingSurface { get; private set; }

    /// <summary>
    /// Elevation in feet above sea level. Immutable after registration.
    /// The most load-bearing park-factor input (Coors Field at 5,280 ft vs. sea level parks).
    /// </summary>
    public int Elevation { get; }

    /// <summary>Seating capacity. Nullable; mutable.</summary>
    public int? Capacity { get; private set; }

    /// <summary>
    /// Outfield dimensions in feet. Nullable — many historical stadiums have no recorded dimensions.
    /// Mutable via <see cref="UpdateAttributes"/>.
    /// </summary>
    public FieldDimensions? Dimensions { get; private set; }

    public IReadOnlyList<StadiumExternalId> ExternalIds => _externalIds.AsReadOnly();

    /// <summary>True if the stadium has no <see cref="ClosedOn"/> date.</summary>
    public bool IsActive => ClosedOn is null;

    // ── Behaviour ─────────────────────────────────────────────────────────────

    /// <summary>
    /// Updates any combination of the mutable attributes. Pass null for a parameter to
    /// leave that attribute unchanged. Use <paramref name="clearCapacity"/> or
    /// <paramref name="clearDimensions"/> to explicitly set those nullable fields to null.
    /// If no attribute actually changes, returns success without raising an event.
    /// </summary>
    public ErrorOr<Success> UpdateAttributes(
        string? name,
        PlayingSurfaceType? playingSurface,
        bool clearCapacity,
        int? newCapacity,
        bool clearDimensions,
        FieldDimensions? newDimensions,
        TimeProvider? timeProvider = null)
    {
        if (name is not null && string.IsNullOrWhiteSpace(name))
            return StadiumDomainErrors.NameCannotBeEmpty;
        if (name is not null && name.Length > 200)
            return StadiumDomainErrors.NameTooLong;
        if (newCapacity.HasValue && newCapacity.Value <= 0)
            return StadiumDomainErrors.CapacityMustBePositive;

        var oldName    = Name;
        var oldSurface = PlayingSurface;
        var oldCapacity    = Capacity;
        var oldDimensions  = Dimensions;

        var changed = false;

        if (name is not null && name.Trim() != Name)
        {
            Name = name.Trim();
            changed = true;
        }

        if (playingSurface.HasValue && playingSurface.Value != PlayingSurface)
        {
            PlayingSurface = playingSurface.Value;
            changed = true;
        }

        var targetCapacity = clearCapacity ? null : (newCapacity ?? Capacity);
        if (targetCapacity != Capacity)
        {
            Capacity = targetCapacity;
            changed = true;
        }

        var targetDimensions = clearDimensions ? null : (newDimensions ?? Dimensions);
        if (targetDimensions != Dimensions)
        {
            Dimensions = targetDimensions;
            changed = true;
        }

        if (changed)
            Raise(new StadiumAttributesUpdated(
                Id,
                oldName, Name,
                oldSurface, PlayingSurface,
                oldCapacity, Capacity,
                oldDimensions, Dimensions,
                (timeProvider ?? TimeProvider.System).GetUtcNow()));

        return Result.Success;
    }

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
        if (Capacity.HasValue && Capacity.Value <= 0)
            throw new DomainException("Stadium capacity must be a positive value.");
        if (ClosedOn.HasValue && ClosedOn.Value <= OpenedOn)
            throw new DomainException("Stadium closing date must be strictly after the opening date.");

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
