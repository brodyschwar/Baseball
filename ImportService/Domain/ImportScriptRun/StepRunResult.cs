using ImportService.Domain.Enums;

namespace ImportService.Domain.ImportScriptRun;

/// <summary>
/// Immutable snapshot of one step's execution within an <see cref="ImportScriptRun"/>.
/// Stored as a JSONB array on the run record — no separate table.
/// </summary>
public record StepRunResult(
    int StepIndex,
    string StepName,
    DateTimeOffset StartedAt,
    DateTimeOffset? CompletedAt,
    StepStatus Status,
    int ItemsProduced,
    int Succeeded,
    int Failed,
    string? ErrorMessage);
