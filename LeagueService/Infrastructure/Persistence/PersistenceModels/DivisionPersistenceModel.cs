namespace LeagueService.Infrastructure.Persistence.PersistenceModels;

public class DivisionPersistenceModel
{
    public Guid   Id           { get; set; }
    public Guid   ConferenceId { get; set; }
    public Guid   StructureId  { get; set; } // denormalized for GetDivisionById
    public Guid   LeagueId     { get; set; } // denormalized for GetDivisionById
    public string Name         { get; set; } = string.Empty;
}
