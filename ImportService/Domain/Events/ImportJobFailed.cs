using ImportService.Domain.ValueObjects;

namespace ImportService.Domain.Events;

[OutboxEventType("import.job-failed")]
public record ImportJobFailed(
    ImportJobId ImportJobId,
    int SucceededRows,
    int FailedRows,
    DateTimeOffset CompletedAt,
    DateTimeOffset OccurredAt) : IDomainEvent;
