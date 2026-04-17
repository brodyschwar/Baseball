using ImportService.Application.Abstractions.Importing;
using ImportService.Application.Abstractions.Repositories;
using ImportService.Domain.ValueObjects;
using Microsoft.Extensions.Logging;

namespace ImportService.Infrastructure.Importing;

public class ImportJobProcessor(
    IImportJobRepository jobRepository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider,
    ILogger<ImportJobProcessor> logger) : IImportJobProcessor
{
    public async Task<bool> MarkResolvingAsync(ImportJobId jobId, CancellationToken ct)
    {
        var result = await jobRepository.GetByIdAsync(jobId, ct);
        if (result.IsError)
        {
            logger.LogWarning("MarkResolvingAsync: job {JobId} not found.", jobId.Value);
            return false;
        }
        var job = result.Value;
        job.MarkResolving();
        jobRepository.Update(job);
        await unitOfWork.CommitAsync(ct);
        return true;
    }

    public async Task<bool> MarkResolutionFailedAsync(ImportJobId jobId, CancellationToken ct)
    {
        var result = await jobRepository.GetByIdAsync(jobId, ct);
        if (result.IsError)
        {
            logger.LogWarning("MarkResolutionFailedAsync: job {JobId} not found.", jobId.Value);
            return false;
        }
        var job = result.Value;
        job.MarkResolutionFailed(timeProvider);
        jobRepository.Update(job);
        await unitOfWork.CommitAsync(ct);
        return true;
    }

    public async Task<bool> MarkProcessingAsync(ImportJobId jobId, CancellationToken ct)
    {
        var result = await jobRepository.GetByIdAsync(jobId, ct);
        if (result.IsError)
        {
            logger.LogWarning("MarkProcessingAsync: job {JobId} not found.", jobId.Value);
            return false;
        }
        var job = result.Value;
        job.MarkProcessing();
        jobRepository.Update(job);
        await unitOfWork.CommitAsync(ct);
        return true;
    }

    public async Task<bool> MarkFailedAsync(ImportJobId jobId, CancellationToken ct)
    {
        var result = await jobRepository.GetByIdAsync(jobId, ct);
        if (result.IsError)
        {
            logger.LogWarning("MarkFailedAsync: job {JobId} not found.", jobId.Value);
            return false;
        }
        var job = result.Value;
        job.MarkFailed(timeProvider);
        jobRepository.Update(job);
        await unitOfWork.CommitAsync(ct);
        return true;
    }
}
