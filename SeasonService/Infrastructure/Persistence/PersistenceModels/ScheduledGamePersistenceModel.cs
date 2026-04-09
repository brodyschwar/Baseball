namespace SeasonService.Infrastructure.Persistence.PersistenceModels;

public class ScheduledGamePersistenceModel
{
    public Guid           Id          { get; set; }

    // FK composite part → seasons(league_id, year)
    public Guid           LeagueId    { get; set; }
    public int            Year        { get; set; }

    public Guid           HomeTeamId  { get; set; }
    public Guid           AwayTeamId  { get; set; }
    public Guid           StadiumId   { get; set; }
    public DateTimeOffset ScheduledAt { get; set; }
    public int            GameType    { get; set; }
    public int            Status      { get; set; }
}
