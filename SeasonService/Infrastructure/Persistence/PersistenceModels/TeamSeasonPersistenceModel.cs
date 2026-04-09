namespace SeasonService.Infrastructure.Persistence.PersistenceModels;

public class TeamSeasonPersistenceModel
{
    // Compound PK: (team_id, league_id, year)
    public Guid TeamId     { get; set; }
    public Guid LeagueId   { get; set; }
    public int  Year       { get; set; }

    public Guid DivisionId   { get; set; }
    public Guid ConferenceId { get; set; }
}
