namespace ImportService.Infrastructure.Persistence.PersistenceModels;

public class ImportScriptRunPersistenceModel
{
    public Guid Id { get; set; }
    public string ScriptId { get; set; } = string.Empty;
    public string ScriptName { get; set; } = string.Empty;

    /// <summary>Run parameters serialized as JSON. Stored as jsonb.</summary>
    public string ParametersJson { get; set; } = "{}";

    public string ConflictMode { get; set; } = string.Empty;
    public string FailureMode { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public int? TotalItems { get; set; }
    public int ProcessedItems { get; set; }
    public int SucceededItems { get; set; }
    public int FailedItems { get; set; }

    /// <summary>Zero-based index of the currently executing step. -1 = not started.</summary>
    public int CurrentStepIndex { get; set; }

    /// <summary>Step execution history serialized as a JSON array. Stored as jsonb.</summary>
    public string StepResultsJson { get; set; } = "[]";

    public string? ErrorMessage { get; set; }
    public string? Summary { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? StartedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public DateTimeOffset? ItemsClearedAt { get; set; }
}
