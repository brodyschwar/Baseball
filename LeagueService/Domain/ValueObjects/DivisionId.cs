namespace LeagueService.Domain.ValueObjects;

public record struct DivisionId(Guid Value)
{
    public static DivisionId New() => new(Guid.NewGuid());
    public static DivisionId FromGuid(Guid guid) => new(guid);
}
