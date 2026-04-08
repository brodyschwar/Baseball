namespace PlayerService.Infrastructure.Persistence.PersistenceModels;

public class PlayerExternalIdPersistenceModel
{
    public Guid   PlayerId { get; set; }
    public int    Source   { get; set; }
    public string Value    { get; set; } = string.Empty;
}
