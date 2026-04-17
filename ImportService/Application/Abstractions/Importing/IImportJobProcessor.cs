using ImportService.Domain.ValueObjects;

namespace ImportService.Application.Abstractions.Importing;

/// <summary>
/// Application-service interface used by the background worker to manage job-level
/// status transitions (resolution phase and all-or-nothing lifecycle).
/// </summary>
public interface IImportJobProcessor
{
    /// <returns><c>true</c> if the transition succeeded; <c>false</c> if the job was not found.</returns>
    Task<bool> MarkResolvingAsync(ImportJobId jobId, CancellationToken ct);
    /// <returns><c>true</c> if the transition succeeded; <c>false</c> if the job was not found.</returns>
    Task<bool> MarkResolutionFailedAsync(ImportJobId jobId, CancellationToken ct);
    /// <returns><c>true</c> if the transition succeeded; <c>false</c> if the job was not found.</returns>
    Task<bool> MarkProcessingAsync(ImportJobId jobId, CancellationToken ct);
    /// <returns><c>true</c> if the transition succeeded; <c>false</c> if the job was not found.</returns>
    Task<bool> MarkFailedAsync(ImportJobId jobId, CancellationToken ct);
}
