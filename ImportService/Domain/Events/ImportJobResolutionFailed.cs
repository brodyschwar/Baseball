using ImportService.Domain.ValueObjects;

namespace ImportService.Domain.Events;

[OutboxEventType("import.job-resolution-failed")]
public record ImportJobResolutionFailed(
    ImportJobId ImportJobId,
    int FailedRows,
    DateTimeOffset OccurredAt) : IDomainEvent;
