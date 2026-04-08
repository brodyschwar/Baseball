namespace PlayerService.Domain.ValueObjects;

public record struct PlayerStatusPeriodId(Guid Value)
{
    public static PlayerStatusPeriodId New() => new(Guid.NewGuid());
    public static PlayerStatusPeriodId FromGuid(Guid guid) => new(guid);
}
