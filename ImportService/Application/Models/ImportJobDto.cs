namespace ImportService.Application.Models;

public record ImportJobDto(
    Guid Id,
    string FileName,
    string EntityType,
    string Source,
    string ConflictMode,
    string FailureMode,
    string Status,
    bool AllOrNothing,
    int TotalRows,
    int SucceededRows,
    int FailedRows,
    DateTimeOffset CreatedAt,
    DateTimeOffset? CompletedAt);
