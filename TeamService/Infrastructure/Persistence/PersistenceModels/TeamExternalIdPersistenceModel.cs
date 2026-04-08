namespace TeamService.Infrastructure.Persistence.PersistenceModels;

public class TeamExternalIdPersistenceModel
{
    public Guid   TeamId { get; set; }
    public int    Source { get; set; }
    public string Value  { get; set; } = string.Empty;
}
