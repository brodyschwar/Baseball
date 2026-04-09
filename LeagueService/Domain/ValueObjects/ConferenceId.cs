namespace LeagueService.Domain.ValueObjects;

public record struct ConferenceId(Guid Value)
{
    public static ConferenceId New() => new(Guid.NewGuid());
    public static ConferenceId FromGuid(Guid guid) => new(guid);
}
