using ImportService.Domain.ValueObjects;

namespace ImportService.Application.Abstractions.Scripts;

public enum ImportScriptProgressEventType
{
    Progress,
    StepStarted,
    StepCompleted,
    Message,
    Completed,
    Failed,
    ItemFailed,
}

public abstract record ImportScriptProgressEvent(
    ImportScriptRunId RunId,
    ImportScriptProgressEventType EventType,
    DateTimeOffset OccurredAt);

public record ProgressEvent(
    ImportScriptRunId RunId,
    DateTimeOffset OccurredAt,
    int ProcessedItems,
    int? TotalItems,
    int SucceededItems,
    int FailedItems,
    string? CurrentStep)
    : ImportScriptProgressEvent(RunId, ImportScriptProgressEventType.Progress, OccurredAt);

public record StepStartedEvent(
    ImportScriptRunId RunId,
    DateTimeOffset OccurredAt,
    int StepIndex,
    string StepName)
    : ImportScriptProgressEvent(RunId, ImportScriptProgressEventType.StepStarted, OccurredAt);

public record StepCompletedEvent(
    ImportScriptRunId RunId,
    DateTimeOffset OccurredAt,
    int StepIndex,
    string StepName,
    int Succeeded,
    int Failed,
    long DurationMs)
    : ImportScriptProgressEvent(RunId, ImportScriptProgressEventType.StepCompleted, OccurredAt);

public record MessageEvent(
    ImportScriptRunId RunId,
    DateTimeOffset OccurredAt,
    string Text)
    : ImportScriptProgressEvent(RunId, ImportScriptProgressEventType.Message, OccurredAt);

public record RunCompletedEvent(
    ImportScriptRunId RunId,
    DateTimeOffset OccurredAt,
    int SucceededItems,
    int FailedItems,
    long DurationMs)
    : ImportScriptProgressEvent(RunId, ImportScriptProgressEventType.Completed, OccurredAt);

public record RunFailedEvent(
    ImportScriptRunId RunId,
    DateTimeOffset OccurredAt,
    string ErrorMessage)
    : ImportScriptProgressEvent(RunId, ImportScriptProgressEventType.Failed, OccurredAt);

public record ItemFailedEvent(
    ImportScriptRunId RunId,
    DateTimeOffset OccurredAt,
    int StepIndex,
    string? ExternalId,
    string? ErrorMessage)
    : ImportScriptProgressEvent(RunId, ImportScriptProgressEventType.ItemFailed, OccurredAt);
