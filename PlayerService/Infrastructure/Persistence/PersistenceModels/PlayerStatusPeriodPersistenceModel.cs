namespace PlayerService.Infrastructure.Persistence.PersistenceModels;

public class PlayerStatusPeriodPersistenceModel
{
    public Guid     Id            { get; set; }
    public Guid     PlayerId      { get; set; }
    public int      Status        { get; set; }
    public DateOnly EffectiveFrom { get; set; }
    public DateOnly? EffectiveTo  { get; set; }
}
