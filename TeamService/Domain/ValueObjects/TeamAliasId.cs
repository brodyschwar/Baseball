namespace TeamService.Domain.ValueObjects;

public record struct TeamAliasId(Guid Value)
{
    public static TeamAliasId New() => new(Guid.NewGuid());
    public static TeamAliasId FromGuid(Guid guid) => new(guid);
}
