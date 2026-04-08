namespace TeamService.Domain.ValueObjects;

public record struct TeamIdentityPeriodId(Guid Value)
{
    public static TeamIdentityPeriodId New() => new(Guid.NewGuid());
    public static TeamIdentityPeriodId FromGuid(Guid guid) => new(guid);
}
