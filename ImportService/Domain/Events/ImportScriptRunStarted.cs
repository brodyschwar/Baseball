using ImportService.Domain.ValueObjects;

namespace ImportService.Domain.Events;

[OutboxEventType("import.script-run-started")]
public record ImportScriptRunStarted(
    ImportScriptRunId RunId,
    string ScriptId,
    DateTimeOffset OccurredAt) : IDomainEvent;
