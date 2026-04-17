using ImportService.Domain.ValueObjects;

namespace ImportService.Domain.Events;

[OutboxEventType("import.script-run-failed")]
public record ImportScriptRunFailed(
    ImportScriptRunId RunId,
    string ScriptId,
    string ErrorMessage,
    DateTimeOffset OccurredAt) : IDomainEvent;
