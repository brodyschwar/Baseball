using ImportService.Application.Abstractions.Importing;
using ImportService.Application.Abstractions.Repositories;
using ImportService.Domain.ValueObjects;

namespace ImportService.Infrastructure.Importing;

public class ImportJobProcessor(
    IImportJobRepository jobRepository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : IImportJobProcessor
{
    public async Task MarkResolvingAsync(ImportJobId jobId, CancellationToken ct)
    {
        var result = await jobRepository.GetByIdAsync(jobId, ct);
        if (result.IsError) return;
        var job = result.Value;
        job.MarkResolving();
        jobRepository.Update(job);
        await unitOfWork.CommitAsync(ct);
    }

    public async Task MarkResolutionFailedAsync(ImportJobId jobId, CancellationToken ct)
    {
        var result = await jobRepository.GetByIdAsync(jobId, ct);
        if (result.IsError) return;
        var job = result.Value;
        job.MarkResolutionFailed(timeProvider);
        jobRepository.Update(job);
        await unitOfWork.CommitAsync(ct);
    }

    public async Task MarkProcessingAsync(ImportJobId jobId, CancellationToken ct)
    {
        var result = await jobRepository.GetByIdAsync(jobId, ct);
        if (result.IsError) return;
        var job = result.Value;
        job.MarkProcessing();
        jobRepository.Update(job);
        await unitOfWork.CommitAsync(ct);
    }

    public async Task MarkFailedAsync(ImportJobId jobId, CancellationToken ct)
    {
        var result = await jobRepository.GetByIdAsync(jobId, ct);
        if (result.IsError) return;
        var job = result.Value;
        job.MarkFailed(timeProvider);
        jobRepository.Update(job);
        await unitOfWork.CommitAsync(ct);
    }
}
