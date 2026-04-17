using ImportService.Domain.Enums;
using ImportService.Domain.ValueObjects;

namespace ImportService.Domain.Events;

[OutboxEventType("import.script-run-created")]
public record ImportScriptRunCreated(
    ImportScriptRunId RunId,
    string ScriptId,
    string ScriptName,
    ConflictMode ConflictMode,
    FailureMode FailureMode,
    DateTimeOffset OccurredAt) : IDomainEvent;
