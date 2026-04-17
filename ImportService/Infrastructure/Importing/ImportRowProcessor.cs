using ImportService.Application.Abstractions.Importing;
using ImportService.Application.Abstractions.Repositories;
using ImportService.Domain.Enums;
using ImportService.Domain.ValueObjects;
using Microsoft.Extensions.Logging;

namespace ImportService.Infrastructure.Importing;

public class ImportRowProcessor(
    IImportJobRepository jobRepository,
    IImportRowRepository rowRepository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider,
    ILogger<ImportRowProcessor> logger) : IImportRowProcessor
{
    public async Task ClaimAsync(ImportRowId rowId, CancellationToken ct)
    {
        var rowResult = await rowRepository.GetByIdAsync(rowId, ct);
        if (rowResult.IsError)
        {
            logger.LogWarning("ImportRow {RowId} not found during Claim; skipping.", rowId.Value);
            return;
        }
        var row = rowResult.Value;
        row.MarkProcessing();
        rowRepository.Update(row);
        await unitOfWork.CommitAsync(ct);
    }

    public async Task CompleteAsync(ImportRowId rowId, DateTimeOffset processedAt, CancellationToken ct)
    {
        var rowResult = await rowRepository.GetByIdAsync(rowId, ct);
        if (rowResult.IsError)
        {
            logger.LogWarning("ImportRow {RowId} not found during Complete; skipping.", rowId.Value);
            return;
        }
        var row = rowResult.Value;

        var jobResult = await jobRepository.GetByIdAsync(row.ImportJobId, ct);
        if (jobResult.IsError)
        {
            logger.LogWarning("ImportJob {JobId} not found during Complete for row {RowId}; skipping.", row.ImportJobId.Value, rowId.Value);
            return;
        }
        var job = jobResult.Value;

        row.MarkSucceeded(processedAt, timeProvider);
        job.RecordRowOutcome(succeeded: true, timeProvider);
        rowRepository.Update(row);
        jobRepository.Update(job);
        await unitOfWork.CommitAsync(ct);
    }

    public async Task FailAsync(ImportRowId rowId, string errorMessage, DateTimeOffset processedAt, CancellationToken ct)
    {
        var rowResult = await rowRepository.GetByIdAsync(rowId, ct);
        if (rowResult.IsError)
        {
            logger.LogWarning("ImportRow {RowId} not found during Fail; skipping.", rowId.Value);
            return;
        }
        var row = rowResult.Value;

        var jobResult = await jobRepository.GetByIdAsync(row.ImportJobId, ct);
        if (jobResult.IsError)
        {
            logger.LogWarning("ImportJob {JobId} not found during Fail for row {RowId}; skipping.", row.ImportJobId.Value, rowId.Value);
            return;
        }
        var job = jobResult.Value;

        // MarkProcessing is idempotent. Handles validation-phase rows still in Pending status
        // (they haven't been claimed yet) as well as already-claimed Processing rows.
        row.MarkProcessing();
        row.MarkFailed(errorMessage, processedAt, timeProvider);
        rowRepository.Update(row);

        // Only record the row outcome during the execution phase. During the resolution pass,
        // the job is in Resolving status — RecordRowOutcome would auto-transition it to Failed,
        // which would conflict with the subsequent MarkResolutionFailed call.
        if (job.Status == ImportJobStatus.Processing)
        {
            job.RecordRowOutcome(succeeded: false, timeProvider);
            jobRepository.Update(job);
        }

        await unitOfWork.CommitAsync(ct);
    }
}
