namespace PlayerService.Infrastructure.Persistence.PersistenceModels;

public class PlayerAliasPersistenceModel
{
    public Guid    Id              { get; set; }
    public Guid    PlayerId        { get; set; }
    public string  Value           { get; set; } = string.Empty;
    public string  NormalizedValue { get; set; } = string.Empty;
    public string? Source          { get; set; }
    public bool    IsPrimary       { get; set; }
}
