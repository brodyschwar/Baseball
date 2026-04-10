using ImportService.Domain.ValueObjects;

namespace ImportService.Domain.Events;

[OutboxEventType("import.job-completed")]
public record ImportJobCompleted(
    ImportJobId ImportJobId,
    int SucceededRows,
    DateTimeOffset CompletedAt,
    DateTimeOffset OccurredAt) : IDomainEvent;
