namespace ImportService.Infrastructure.Persistence.PersistenceModels;

public class ImportRowPersistenceModel
{
    public Guid Id { get; set; }
    public Guid ImportJobId { get; set; }
    public string EntityType { get; set; } = string.Empty;
    public string Source { get; set; } = string.Empty;
    public string ExternalId { get; set; } = string.Empty;
    public string RawPayload { get; set; } = string.Empty;

    /// <summary>
    /// Serialized <c>ResolvedAction</c> JSON. Null in normal mode; set after the AllOrNothing
    /// resolve pass so the load phase executes the pre-computed action.
    /// </summary>
    public string? ResolvedAction { get; set; }

    public string Status { get; set; } = string.Empty;
    public string? ErrorMessage { get; set; }
    public DateTimeOffset? ProcessedAt { get; set; }

    /// <summary>
    /// Denormalized entity priority for efficient priority-ordered polling queries.
    /// Set from <c>ImportPriority.For(EntityType)</c> on insert.
    /// </summary>
    public int Priority { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
