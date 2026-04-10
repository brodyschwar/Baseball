using ImportService.Domain.ValueObjects;

namespace ImportService.Domain.Events;

[OutboxEventType("import.row-failed")]
public record ImportRowFailed(
    ImportRowId ImportRowId,
    ImportJobId ImportJobId,
    string ErrorMessage,
    DateTimeOffset ProcessedAt,
    DateTimeOffset OccurredAt) : IDomainEvent;
