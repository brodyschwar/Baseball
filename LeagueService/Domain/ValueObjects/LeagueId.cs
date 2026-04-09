namespace LeagueService.Domain.ValueObjects;

public record struct LeagueId(Guid Value)
{
    public static LeagueId New() => new(Guid.NewGuid());
    public static LeagueId FromGuid(Guid guid) => new(guid);
}
