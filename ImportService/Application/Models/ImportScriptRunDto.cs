namespace ImportService.Application.Models;

public record StepRunResultDto(
    int StepIndex,
    string StepName,
    string Status,
    int ItemsProduced,
    int Succeeded,
    int Failed,
    string? ErrorMessage,
    DateTimeOffset StartedAt,
    DateTimeOffset? CompletedAt);

public record ImportScriptRunDto(
    Guid Id,
    string ScriptId,
    string ScriptName,
    string ParametersJson,
    string ConflictMode,
    string FailureMode,
    string Status,
    int? TotalItems,
    int ProcessedItems,
    int SucceededItems,
    int FailedItems,
    int CurrentStepIndex,
    IReadOnlyList<StepRunResultDto> StepResults,
    string? ErrorMessage,
    string? Summary,
    DateTimeOffset CreatedAt,
    DateTimeOffset? StartedAt,
    DateTimeOffset? CompletedAt,
    DateTimeOffset? ItemsClearedAt);
