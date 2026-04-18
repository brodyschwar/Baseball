namespace StadiumService.Domain.ValueObjects;

/// <summary>
/// Strongly-typed identifier for a <see cref="Stadium.StadiumAttributesPeriod"/> child entity.
/// Minted via <see cref="New()"/>; rehydrated via <see cref="From(Guid)"/>.
/// </summary>
public record struct StadiumAttributesPeriodId(Guid Value)
{
    public static StadiumAttributesPeriodId New() => new(Guid.NewGuid());
    public static StadiumAttributesPeriodId From(Guid value) => new(value);
}
