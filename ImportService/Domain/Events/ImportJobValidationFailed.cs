using ImportService.Domain.ValueObjects;

namespace ImportService.Domain.Events;

[OutboxEventType("import.job-validation-failed")]
public record ImportJobValidationFailed(
    ImportJobId ImportJobId,
    int FailedRows,
    DateTimeOffset OccurredAt) : IDomainEvent;
