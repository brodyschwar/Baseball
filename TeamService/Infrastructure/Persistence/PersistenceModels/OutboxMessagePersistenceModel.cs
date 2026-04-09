namespace TeamService.Infrastructure.Persistence.PersistenceModels;

/// <summary>
/// EF Core entity for the <c>outbox_messages</c> table. Each row is a domain event
/// captured during a unit of work and committed atomically with the aggregate
/// state changes that produced it. A separate publisher process drains the table.
/// </summary>
public class OutboxMessagePersistenceModel
{
    public Guid            Id          { get; set; }
    public string          EventType   { get; set; } = string.Empty;
    public string          Payload     { get; set; } = string.Empty;
    public DateTimeOffset  OccurredAt  { get; set; }
    public DateTimeOffset? ProcessedAt { get; set; }
    public int             RetryCount  { get; set; }
}
