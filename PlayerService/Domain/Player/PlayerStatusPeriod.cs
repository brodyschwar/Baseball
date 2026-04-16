using PlayerService.Domain.Enums;
using PlayerService.Domain.ValueObjects;

namespace PlayerService.Domain.Player;

/// <summary>
/// A half-open interval <c>[EffectiveFrom, EffectiveTo)</c> during which a player held
/// a particular <see cref="PlayerStatus"/>. The currently-open period has
/// <see cref="EffectiveTo"/> set to <c>null</c>. Owned by the <see cref="Player"/>
/// aggregate; the aggregate enforces contiguity, ordering, and the single-open invariant.
/// </summary>
public class PlayerStatusPeriod : Entity<PlayerStatusPeriodId>
{
    public PlayerStatusPeriod(
        PlayerStatusPeriodId id,
        PlayerStatus status,
        DateOnly effectiveFrom,
        DateOnly? effectiveTo)
        : base(id)
    {
        if (effectiveTo is { } to && to < effectiveFrom)
            throw new DomainException("Player status period EffectiveTo must be on or after EffectiveFrom.");

        Status = status;
        EffectiveFrom = effectiveFrom;
        EffectiveTo = effectiveTo;
    }

    public PlayerStatus Status { get; }
    public DateOnly EffectiveFrom { get; }
    public DateOnly? EffectiveTo { get; private set; }

    public bool IsOpen => EffectiveTo is null;

    public bool Contains(DateOnly date) =>
        date >= EffectiveFrom && (EffectiveTo is null || date < EffectiveTo);

    public void Close(DateOnly effectiveTo)
    {
        if (effectiveTo < EffectiveFrom)
            throw new DomainException("Cannot close a status period before it began.");
        EffectiveTo = effectiveTo;
    }

    /// <summary>
    /// Sets <see cref="EffectiveTo"/> to an arbitrary value, including <c>null</c>
    /// (re-opening the period). For use only by the <see cref="Player"/> aggregate
    /// during history revision operations.
    /// </summary>
    internal void SetEffectiveTo(DateOnly? newTo)
    {
        if (newTo.HasValue && newTo.Value < EffectiveFrom)
            throw new DomainException("Cannot set EffectiveTo before EffectiveFrom.");
        EffectiveTo = newTo;
    }
}
