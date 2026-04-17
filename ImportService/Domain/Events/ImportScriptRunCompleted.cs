using ImportService.Domain.ValueObjects;

namespace ImportService.Domain.Events;

[OutboxEventType("import.script-run-completed")]
public record ImportScriptRunCompleted(
    ImportScriptRunId RunId,
    string ScriptId,
    int SucceededItems,
    int FailedItems,
    DateTimeOffset OccurredAt) : IDomainEvent;
