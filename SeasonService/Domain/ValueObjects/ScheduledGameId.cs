namespace SeasonService.Domain.ValueObjects;

public record struct ScheduledGameId(Guid Value)
{
    public static ScheduledGameId New() => new(Guid.NewGuid());
    public static ScheduledGameId From(Guid guid) => new(guid);
}
