namespace ImportService.Infrastructure.Persistence.Mappers;

/// <summary>
/// Stable serialization DTO for <see cref="Domain.ImportScriptRun.StepRunResult"/>.
/// Decouples the JSONB schema from the domain record and survives future property renames.
/// </summary>
internal record StepRunResultSerializable(
    int StepIndex,
    string StepName,
    DateTimeOffset StartedAt,
    DateTimeOffset? CompletedAt,
    string Status,
    int ItemsProduced,
    int Succeeded,
    int Failed,
    string? ErrorMessage);
