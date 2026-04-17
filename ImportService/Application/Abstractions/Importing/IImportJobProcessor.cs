using ImportService.Domain.ValueObjects;

namespace ImportService.Application.Abstractions.Importing;

/// <summary>
/// Application-service interface used by the background worker to manage job-level
/// status transitions (resolution phase and all-or-nothing lifecycle).
/// </summary>
public interface IImportJobProcessor
{
    Task MarkResolvingAsync(ImportJobId jobId, CancellationToken ct);
    Task MarkResolutionFailedAsync(ImportJobId jobId, CancellationToken ct);
    Task MarkProcessingAsync(ImportJobId jobId, CancellationToken ct);
    Task MarkFailedAsync(ImportJobId jobId, CancellationToken ct);
}
