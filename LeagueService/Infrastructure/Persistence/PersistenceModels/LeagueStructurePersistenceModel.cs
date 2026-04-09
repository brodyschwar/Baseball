namespace LeagueService.Infrastructure.Persistence.PersistenceModels;

public class LeagueStructurePersistenceModel
{
    public Guid     Id            { get; set; }
    public Guid     LeagueId      { get; set; }
    public DateOnly EffectiveFrom { get; set; }
    public DateOnly? EffectiveTo  { get; set; }

    public List<ConferencePersistenceModel> Conferences { get; set; } = [];
}
