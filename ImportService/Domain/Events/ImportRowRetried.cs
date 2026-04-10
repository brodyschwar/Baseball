using ImportService.Domain.ValueObjects;

namespace ImportService.Domain.Events;

[OutboxEventType("import.row-retried")]
public record ImportRowRetried(
    ImportRowId ImportRowId,
    ImportJobId ImportJobId,
    DateTimeOffset OccurredAt) : IDomainEvent;
