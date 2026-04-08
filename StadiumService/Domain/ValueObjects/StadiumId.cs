namespace StadiumService.Domain.ValueObjects;

public record struct StadiumId(Guid Value)
{
    public static StadiumId New() => new(Guid.NewGuid());
    public static StadiumId FromGuid(Guid guid) => new(guid);
}
