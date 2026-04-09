namespace LeagueService.Infrastructure.Persistence.PersistenceModels;

public class LeagueExternalIdPersistenceModel
{
    public Guid   LeagueId { get; set; }
    public int    Source   { get; set; }
    public string Value    { get; set; } = string.Empty;
}
