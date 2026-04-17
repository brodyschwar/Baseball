namespace ImportService.Application.Models;

public record ImportRowDto(
    Guid Id,
    Guid ImportJobId,
    string EntityType,
    string Source,
    string ExternalId,
    string? ResolvedAction,
    string Status,
    string? ErrorMessage,
    DateTimeOffset? ProcessedAt);
