using ImportService.Domain.ValueObjects;

namespace ImportService.Application.Abstractions.Importing;

/// <summary>
/// Application-service interface used by the background worker to manage job-level
/// status transitions (validation phase and all-or-nothing lifecycle).
/// </summary>
public interface IImportJobProcessor
{
    Task MarkValidatingAsync(ImportJobId jobId, CancellationToken ct);
    Task MarkValidationFailedAsync(ImportJobId jobId, CancellationToken ct);
    Task MarkProcessingAsync(ImportJobId jobId, CancellationToken ct);
}
