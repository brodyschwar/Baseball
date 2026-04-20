using ImportService.Application.Abstractions.Contexts;
using ImportService.Application.Abstractions.Importing;
using ImportService.Application.Abstractions.Pipeline;
using ImportService.Application.Abstractions.Repositories;
using ImportService.Domain.Enums;
using ImportService.Domain.ImportRow;
using ImportService.Domain.ValueObjects;
using ImportService.Infrastructure.Pipeline;
using Microsoft.Extensions.Options;

namespace ImportService.Infrastructure.BackgroundServices;

/// <summary>
/// Background service that drives the CSV import pipeline on a fixed interval.
///
/// Each poll cycle:
/// 1. Detects any AllOrNothing jobs in Pending status and runs a full Resolve pass.
///    If any row resolves to <see cref="FailAction"/>, the job is aborted before writes.
/// 2. Fetches the next batch of Pending rows (priority-ordered, only from Processing jobs)
///    and processes each through Resolve → Load via <see cref="IImportPipelineDispatcher"/>.
///
/// A new DI scope is created per cycle so scoped services (EF DbContext) are disposed cleanly.
/// </summary>
public sealed class ImportPollingWorker(
    IServiceScopeFactory scopeFactory,
    IOptions<ImportPollingOptions> options,
    ILogger<ImportPollingWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation(
            "Import polling worker started (interval={Interval}s, batchSize={BatchSize})",
            options.Value.PollingIntervalSeconds,
            options.Value.BatchSize);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await PollAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Unhandled exception during import poll cycle");
            }

            try
            {
                await Task.Delay(options.Value.PollingInterval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }

        logger.LogInformation("Import polling worker stopped");
    }

    private async Task PollAsync(CancellationToken ct)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var sp = scope.ServiceProvider;

        var queryContext      = sp.GetRequiredService<IImportDbQueryContext>();
        var jobRepository     = sp.GetRequiredService<IImportJobRepository>();
        var jobProcessor      = sp.GetRequiredService<IImportJobProcessor>();
        var rowRepository     = sp.GetRequiredService<IImportRowRepository>();
        var rowProcessor      = sp.GetRequiredService<IImportRowProcessor>();
        var pipelineDispatcher = sp.GetRequiredService<IImportPipelineDispatcher>();
        var timeProvider      = sp.GetRequiredService<TimeProvider>();

        // Phase 1 — AllOrNothing resolution pass
        var pendingAoNJobIds = await queryContext.GetPendingAllOrNothingJobIdsAsync(ct);
        foreach (var rawId in pendingAoNJobIds)
        {
            var jobId = ImportJobId.From(rawId);
            await RunResolutionPhaseAsync(
                jobId, jobRepository, jobProcessor, rowRepository, rowProcessor,
                pipelineDispatcher, timeProvider, ct);
        }

        // Phase 1b — Transition non-AllOrNothing Pending jobs → Processing
        var pendingNormalJobIds = await queryContext.GetPendingNormalJobIdsAsync(ct);
        foreach (var rawId in pendingNormalJobIds)
        {
            var jobId = ImportJobId.From(rawId);
            await jobProcessor.MarkProcessingAsync(jobId, ct);
        }

        // Phase 2 — Normal row processing
        var batch = await rowRepository.GetPendingBatchAsync(options.Value.BatchSize, ct);
        foreach (var row in batch)
        {
            var halt = await ProcessRowAsync(row, jobRepository, jobProcessor, rowProcessor, pipelineDispatcher, timeProvider, ct);
            if (halt) break;
        }
    }

    /// <summary>
    /// Full Resolve pass for an AllOrNothing job. Serialises each row's <see cref="ResolvedAction"/>
    /// then either aborts (any FailAction) or transitions the job to Processing.
    /// </summary>
    private async Task RunResolutionPhaseAsync(
        ImportJobId jobId,
        IImportJobRepository jobRepository,
        IImportJobProcessor jobProcessor,
        IImportRowRepository rowRepository,
        IImportRowProcessor rowProcessor,
        IImportPipelineDispatcher pipelineDispatcher,
        TimeProvider timeProvider,
        CancellationToken ct)
    {
        var jobResult = await jobRepository.GetByIdAsync(jobId, ct);
        if (jobResult.IsError)
        {
            logger.LogWarning("AllOrNothing job {JobId} not found during resolution phase", jobId.Value);
            return;
        }

        var job = jobResult.Value;
        if (!await jobProcessor.MarkResolvingAsync(jobId, ct))
        {
            logger.LogWarning("Skipping AllOrNothing resolution for job {JobId}: job not found during MarkResolving.", jobId.Value);
            return;
        }

        var rows = await rowRepository.GetAllPendingForJobAsync(jobId, ct);
        var failures = new List<(ImportRow Row, string Reason)>();

        foreach (var row in rows)
        {
            row.MarkResolving();
            try
            {
                var action = await pipelineDispatcher.ResolveAsync(row, job.ConflictMode, ct);
                var serialized = ResolvedActionSerializer.Serialize(action);
                row.MarkResolved(serialized);

                if (action is FailAction fail)
                    failures.Add((row, fail.Reason));
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Unexpected error resolving row {RowId}", row.Id.Value);
                failures.Add((row, $"Unexpected error during resolution: {ex.Message}"));
            }
        }

        var now = timeProvider.GetUtcNow();
        if (failures.Count > 0)
        {
            foreach (var (row, reason) in failures)
                await rowProcessor.FailAsync(row.Id, $"[Resolution] {reason}", now, ct);

            await jobProcessor.MarkResolutionFailedAsync(jobId, ct);
        }
        else
        {
            await jobProcessor.MarkProcessingAsync(jobId, ct);
        }
    }

    /// <summary>
    /// Resolve → Load for a single row. Returns <c>true</c> when the batch loop should halt
    /// (i.e., the row failed and the job's <see cref="FailureMode"/> is <c>StopOnFirstFailure</c>).
    /// </summary>
    private async Task<bool> ProcessRowAsync(
        ImportRow row,
        IImportJobRepository jobRepository,
        IImportJobProcessor jobProcessor,
        IImportRowProcessor rowProcessor,
        IImportPipelineDispatcher pipelineDispatcher,
        TimeProvider timeProvider,
        CancellationToken ct)
    {
        await rowProcessor.ClaimAsync(row.Id, ct);

        var now = timeProvider.GetUtcNow();
        bool succeeded;
        try
        {
            ResolvedAction action;

            action = row.ResolvedAction is not null
                ? ResolvedActionSerializer.Deserialize(row.ResolvedAction)
                : await ResolveRowAsync(row, jobRepository, pipelineDispatcher, ct);

            switch (action)
            {
                case SkipAction:
                    await rowProcessor.CompleteAsync(row.Id, now, ct);
                    logger.LogDebug("Row {ExternalId} in job {JobId} skipped (conflict check)",
                        row.ExternalId, row.ImportJobId.Value);
                    succeeded = true;
                    break;

                case FailAction fail:
                    await rowProcessor.FailAsync(row.Id, fail.Reason, now, ct);
                    logger.LogWarning("Row {ExternalId} in job {JobId} failed during resolve: {ErrorMessage}",
                        row.ExternalId, row.ImportJobId.Value, fail.Reason);
                    succeeded = false;
                    break;

                default:
                    var result = await pipelineDispatcher.LoadAsync(action, ct);
                    succeeded = result.IsSuccess;
                    if (succeeded)
                    {
                        await rowProcessor.CompleteAsync(row.Id, now, ct);
                        logger.LogDebug("Row {ExternalId} in job {JobId} loaded successfully",
                            row.ExternalId, row.ImportJobId.Value);
                    }
                    else
                    {
                        await rowProcessor.FailAsync(row.Id, result.ErrorMessage!, now, ct);
                        logger.LogWarning("Row {ExternalId} in job {JobId} failed during load: {ErrorMessage}",
                            row.ExternalId, row.ImportJobId.Value, result.ErrorMessage);
                    }
                    break;
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled exception processing row {RowId} (entityType={EntityType})",
                row.Id.Value, row.EntityType);
            await rowProcessor.FailAsync(row.Id, $"Unexpected error: {ex.Message}", now, ct);
            succeeded = false;
        }

        if (succeeded)
            return false;

        var jobResult = await jobRepository.GetByIdAsync(row.ImportJobId, ct);
        if (!jobResult.IsError && jobResult.Value.FailureMode == FailureMode.StopOnFirstFailure)
        {
            logger.LogWarning("Job {JobId} halted by StopOnFirstFailure after row {ExternalId} failed",
                row.ImportJobId.Value, row.ExternalId);
            await jobProcessor.MarkFailedAsync(row.ImportJobId, ct);
            return true;
        }

        return false;
    }

    private async Task<ResolvedAction> ResolveRowAsync(
        ImportRow row,
        IImportJobRepository jobRepository,
        IImportPipelineDispatcher pipelineDispatcher,
        CancellationToken ct)
    {
        var jobResult = await jobRepository.GetByIdAsync(row.ImportJobId, ct);
        var conflictMode = jobResult.IsError ? ConflictMode.SkipExisting : jobResult.Value.ConflictMode;
        return await pipelineDispatcher.ResolveAsync(row, conflictMode, ct);
    }
}
