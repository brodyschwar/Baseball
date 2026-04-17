using ImportService.Domain.Enums;
using ImportService.Domain.ValueObjects;

namespace ImportService.Domain.Events;

[OutboxEventType("import.job-created")]
public record ImportJobCreated(
    ImportJobId ImportJobId,
    string FileName,
    EntityType EntityType,
    ImportSource Source,
    ConflictMode ConflictMode,
    FailureMode FailureMode,
    int TotalRows,
    bool AllOrNothing,
    DateTimeOffset OccurredAt) : IDomainEvent;
