using ImportService.Domain.ValueObjects;

namespace ImportService.Application.Abstractions.Importing;

/// <summary>
/// Application-service interface used by the background worker to manage row + job
/// status transitions atomically. Encapsulates the load-transition-save pattern
/// so the worker itself stays thin.
/// </summary>
public interface IImportRowProcessor
{
    Task ClaimAsync(ImportRowId rowId, CancellationToken ct);
    Task CompleteAsync(ImportRowId rowId, DateTimeOffset processedAt, CancellationToken ct);
    Task FailAsync(ImportRowId rowId, string errorMessage, DateTimeOffset processedAt, CancellationToken ct);
}
