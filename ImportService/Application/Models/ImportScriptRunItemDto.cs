namespace ImportService.Application.Models;

public record ImportScriptRunItemDto(
    Guid Id,
    int StepIndex,
    string? ExternalId,
    bool Succeeded,
    string? ErrorMessage,
    DateTimeOffset OccurredAt);
