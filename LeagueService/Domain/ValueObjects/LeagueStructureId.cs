namespace LeagueService.Domain.ValueObjects;

public record struct LeagueStructureId(Guid Value)
{
    public static LeagueStructureId New() => new(Guid.NewGuid());
    public static LeagueStructureId FromGuid(Guid guid) => new(guid);
}
