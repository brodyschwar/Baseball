namespace ImportService.Application.Models;

public record ImportJobDto(
    Guid Id,
    string FileName,
    string EntityType,
    string Source,
    string Status,
    bool AllOrNothing,
    int TotalRows,
    int SucceededRows,
    int FailedRows,
    DateTimeOffset CreatedAt,
    DateTimeOffset? CompletedAt);
