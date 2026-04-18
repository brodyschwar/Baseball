using StadiumService.Domain.Enums;
using StadiumService.Domain.ValueObjects;

namespace StadiumService.Domain.Stadium;

/// <summary>
/// A half-open interval <c>[EffectiveFrom, EffectiveTo)</c> during which a stadium held
/// a particular set of physical attributes (playing surface, roof type, capacity, dimensions).
/// The currently-open period has <see cref="EffectiveTo"/> set to <c>null</c>.
///
/// Owned by the <see cref="Stadium"/> aggregate; the aggregate enforces contiguity, ordering,
/// and the single-open invariant. Because stadiums store historical reference data, periods
/// are mutable — <see cref="SetEffectiveTo"/> allows the aggregate to revise boundary dates
/// during historical backfill operations without breaking invariants.
/// </summary>
public sealed class StadiumAttributesPeriod : Entity<StadiumAttributesPeriodId>
{
    public StadiumAttributesPeriod(
        StadiumAttributesPeriodId id,
        PlayingSurfaceType playingSurface,
        RoofType roofType,
        int? capacity,
        FieldDimensions? dimensions,
        DateOnly effectiveFrom,
        DateOnly? effectiveTo)
        : base(id)
    {
        if (effectiveTo is { } to && to < effectiveFrom)
            throw new DomainException(
                "Stadium attribute period EffectiveTo must be on or after EffectiveFrom.");

        PlayingSurface = playingSurface;
        RoofType       = roofType;
        Capacity       = capacity;
        Dimensions     = dimensions;
        EffectiveFrom  = effectiveFrom;
        EffectiveTo    = effectiveTo;
    }

    // ── Properties ────────────────────────────────────────────────────────────

    public PlayingSurfaceType PlayingSurface { get; }
    public RoofType           RoofType       { get; }
    public int?               Capacity       { get; }
    public FieldDimensions?   Dimensions     { get; }
    public DateOnly           EffectiveFrom  { get; }
    public DateOnly?          EffectiveTo    { get; private set; }

    /// <summary>True when this is the currently-active period (<see cref="EffectiveTo"/> is null).</summary>
    public bool IsOpen => EffectiveTo is null;

    /// <summary>
    /// Half-open interval containment check: <c>EffectiveFrom &lt;= date AND (EffectiveTo IS NULL OR EffectiveTo &gt; date)</c>.
    /// </summary>
    public bool Contains(DateOnly date) =>
        date >= EffectiveFrom && (EffectiveTo is null || date < EffectiveTo.Value);

    // ── Mutators (aggregate-internal) ─────────────────────────────────────────

    /// <summary>
    /// Closes this period by setting <see cref="EffectiveTo"/>. Called by the aggregate
    /// when a newer attribute period opens.
    /// </summary>
    public void Close(DateOnly effectiveTo)
    {
        if (effectiveTo < EffectiveFrom)
            throw new DomainException("Cannot close a stadium attributes period before it began.");
        EffectiveTo = effectiveTo;
    }

    /// <summary>
    /// Sets <see cref="EffectiveTo"/> to an arbitrary value, including <c>null</c>
    /// (re-opening the period). For use only by the <see cref="Stadium"/> aggregate
    /// during historical data revision operations.
    /// </summary>
    internal void SetEffectiveTo(DateOnly? newTo)
    {
        if (newTo.HasValue && newTo.Value < EffectiveFrom)
            throw new DomainException("Cannot set EffectiveTo before EffectiveFrom.");
        EffectiveTo = newTo;
    }
}
