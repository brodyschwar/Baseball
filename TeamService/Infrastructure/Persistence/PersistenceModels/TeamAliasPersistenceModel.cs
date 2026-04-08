namespace TeamService.Infrastructure.Persistence.PersistenceModels;

public class TeamAliasPersistenceModel
{
    public Guid    Id              { get; set; }
    public Guid    TeamId          { get; set; }
    public string  Value           { get; set; } = string.Empty;
    public string  NormalizedValue { get; set; } = string.Empty;
    public string? Source          { get; set; }
    public bool    IsPrimary       { get; set; }
}
