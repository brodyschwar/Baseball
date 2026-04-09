namespace LeagueService.Infrastructure.Persistence.PersistenceModels;

public class LeaguePersistenceModel
{
    public Guid   Id           { get; set; }
    public string Name         { get; set; } = string.Empty;
    public string Abbreviation { get; set; } = string.Empty;

    public List<LeagueStructurePersistenceModel>  Structures  { get; set; } = [];
    public List<LeagueExternalIdPersistenceModel> ExternalIds { get; set; } = [];
}
