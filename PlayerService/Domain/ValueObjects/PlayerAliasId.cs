namespace PlayerService.Domain.ValueObjects;

public record struct PlayerAliasId(Guid Value)
{
    public static PlayerAliasId New() => new(Guid.NewGuid());
    public static PlayerAliasId FromGuid(Guid guid) => new(guid);
}
