using ImportService.Domain.Enums;
using ImportService.Domain.ValueObjects;

namespace ImportService.Domain.Events;

[OutboxEventType("import.job-created")]
public record ImportJobCreated(
    ImportJobId ImportJobId,
    string FileName,
    EntityType EntityType,
    ImportSource Source,
    int TotalRows,
    bool AllOrNothing,
    DateTimeOffset OccurredAt) : IDomainEvent;
