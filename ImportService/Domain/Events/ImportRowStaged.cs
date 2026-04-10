using ImportService.Domain.Enums;
using ImportService.Domain.ValueObjects;

namespace ImportService.Domain.Events;

[OutboxEventType("import.row-staged")]
public record ImportRowStaged(
    ImportRowId ImportRowId,
    ImportJobId ImportJobId,
    EntityType EntityType,
    ImportSource Source,
    string ExternalId,
    DateTimeOffset OccurredAt) : IDomainEvent;
