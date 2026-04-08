namespace PlayerService.Domain.ValueObjects;

public record struct PlayerId(Guid Value)
{
    public static PlayerId New() => new(Guid.NewGuid());
    public static PlayerId FromGuid(Guid guid) => new(guid);
}
