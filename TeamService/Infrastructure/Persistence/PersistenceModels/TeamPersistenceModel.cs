namespace TeamService.Infrastructure.Persistence.PersistenceModels;

public class TeamPersistenceModel
{
    public Guid Id { get; set; }

    public List<TeamIdentityPeriodPersistenceModel> IdentityPeriods { get; set; } = [];
    public List<TeamAliasPersistenceModel>          Aliases          { get; set; } = [];
    public List<TeamExternalIdPersistenceModel>     ExternalIds      { get; set; } = [];
}
