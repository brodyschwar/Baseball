namespace ImportService.Infrastructure.Persistence.PersistenceModels;

public class ImportScriptRunItemPersistenceModel
{
    public Guid Id { get; set; }
    public Guid RunId { get; set; }
    public int StepIndex { get; set; }
    public string? ExternalId { get; set; }
    public bool Succeeded { get; set; }
    public string? ErrorMessage { get; set; }
    public DateTimeOffset OccurredAt { get; set; }
}
