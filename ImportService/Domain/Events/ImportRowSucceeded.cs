using ImportService.Domain.ValueObjects;

namespace ImportService.Domain.Events;

[OutboxEventType("import.row-succeeded")]
public record ImportRowSucceeded(
    ImportRowId ImportRowId,
    ImportJobId ImportJobId,
    DateTimeOffset ProcessedAt,
    DateTimeOffset OccurredAt) : IDomainEvent;
