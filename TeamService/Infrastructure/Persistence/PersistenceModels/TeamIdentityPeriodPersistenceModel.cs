namespace TeamService.Infrastructure.Persistence.PersistenceModels;

public class TeamIdentityPeriodPersistenceModel
{
    public Guid     Id            { get; set; }
    public Guid     TeamId        { get; set; }
    public string?  City          { get; set; }
    public string   Nickname      { get; set; } = string.Empty;
    public string   Abbreviation  { get; set; } = string.Empty;
    public int?     ChangeReason  { get; set; }
    public DateOnly EffectiveFrom { get; set; }
    public DateOnly? EffectiveTo  { get; set; }
}
