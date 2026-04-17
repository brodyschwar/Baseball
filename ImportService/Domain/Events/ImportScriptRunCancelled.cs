using ImportService.Domain.ValueObjects;

namespace ImportService.Domain.Events;

[OutboxEventType("import.script-run-cancelled")]
public record ImportScriptRunCancelled(
    ImportScriptRunId RunId,
    string ScriptId,
    DateTimeOffset OccurredAt) : IDomainEvent;
