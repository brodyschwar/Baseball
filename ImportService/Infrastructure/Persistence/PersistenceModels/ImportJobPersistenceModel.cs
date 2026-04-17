namespace ImportService.Infrastructure.Persistence.PersistenceModels;

public class ImportJobPersistenceModel
{
    public Guid Id { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public string Source { get; set; } = string.Empty;
    public string ConflictMode { get; set; } = string.Empty;
    public string FailureMode { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public bool AllOrNothing { get; set; }
    public int TotalRows { get; set; }
    public int SucceededRows { get; set; }
    public int FailedRows { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
}
