namespace LeagueService.Infrastructure.Persistence.PersistenceModels;

public class ConferencePersistenceModel
{
    public Guid   Id          { get; set; }
    public Guid   StructureId { get; set; }
    public Guid   LeagueId    { get; set; } // denormalized for queries
    public string Name        { get; set; } = string.Empty;

    public List<DivisionPersistenceModel> Divisions { get; set; } = [];
}
