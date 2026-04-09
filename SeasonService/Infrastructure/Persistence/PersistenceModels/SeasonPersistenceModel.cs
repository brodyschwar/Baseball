namespace SeasonService.Infrastructure.Persistence.PersistenceModels;

public class SeasonPersistenceModel
{
    public Guid LeagueId { get; set; }
    public int  Year     { get; set; }

    public List<TeamSeasonPersistenceModel> TeamSeasons { get; set; } = [];
}
