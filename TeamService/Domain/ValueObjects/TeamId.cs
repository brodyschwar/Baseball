namespace TeamService.Domain.ValueObjects;

public record struct TeamId(Guid Value)
{
    public static TeamId New() => new(Guid.NewGuid());
    public static TeamId FromGuid(Guid guid) => new(guid);
}
