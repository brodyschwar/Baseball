using ImportService.Application.Abstractions.Contexts;
using ImportService.Application.Abstractions.Importing;
using ImportService.Application.Abstractions.Repositories;
using ImportService.Domain.ImportRow;
using ImportService.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ImportService.Infrastructure.BackgroundServices;

/// <summary>
/// Background service that drives the import pipeline on a fixed interval.
///
/// Each poll cycle:
/// 1. Detects any all-or-nothing jobs in Pending status and runs their validation phase.
/// 2. Fetches the next batch of Pending rows (priority-ordered, only from Processing jobs)
///    and dispatches each row to its registered <see cref="IEntityImporterDispatcher"/>.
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
        var jobProcessor      = sp.GetRequiredService<IImportJobProcessor>();
        var rowRepository     = sp.GetRequiredService<IImportRowRepository>();
        var rowProcessor      = sp.GetRequiredService<IImportRowProcessor>();
        var importDispatcher  = sp.GetRequiredService<IEntityImporterDispatcher>();
        var timeProvider      = sp.GetRequiredService<TimeProvider>();

        // Phase 1 — All-or-nothing validation pass
        var pendingAoNJobIds = await queryContext.ImportJobs
            .Where(j => j.Status == "Pending" && j.AllOrNothing)
            .Select(j => j.Id)
            .ToListAsync(ct);

        foreach (var rawId in pendingAoNJobIds)
        {
            var jobId = ImportJobId.From(rawId);
            await RunValidationPhaseAsync(
                jobId, jobProcessor, rowRepository, rowProcessor, importDispatcher, timeProvider, ct);
        }

        // Phase 2 — Normal row processing
        var batch = await rowRepository.GetPendingBatchAsync(options.Value.BatchSize, ct);
        foreach (var row in batch)
            await ProcessRowAsync(row, rowProcessor, importDispatcher, timeProvider, ct);
    }

    private async Task RunValidationPhaseAsync(
        ImportJobId jobId,
        IImportJobProcessor jobProcessor,
        IImportRowRepository rowRepository,
        IImportRowProcessor rowProcessor,
        IEntityImporterDispatcher importDispatcher,
        TimeProvider timeProvider,
        CancellationToken ct)
    {
        await jobProcessor.MarkValidatingAsync(jobId, ct);

        var rows = await rowRepository.GetAllPendingForJobAsync(jobId, ct);
        var failures = new List<(ImportRow Row, string Error)>();

        foreach (var row in rows)
        {
            var result = await importDispatcher.DispatchValidateAsync(row, ct);
            if (!result.IsSuccess)
                failures.Add((row, result.ErrorMessage ?? "Validation failed."));
        }

        if (failures.Count > 0)
        {
            var now = timeProvider.GetUtcNow();
            foreach (var (row, error) in failures)
                await rowProcessor.FailAsync(row.Id, $"[Validation] {error}", now, ct);

            await jobProcessor.MarkValidationFailedAsync(jobId, ct);
        }
        else
        {
            await jobProcessor.MarkProcessingAsync(jobId, ct);
        }
    }

    private async Task ProcessRowAsync(
        ImportRow row,
        IImportRowProcessor rowProcessor,
        IEntityImporterDispatcher importDispatcher,
        TimeProvider timeProvider,
        CancellationToken ct)
    {
        await rowProcessor.ClaimAsync(row.Id, ct);

        ImportResult result;
        try
        {
            result = await importDispatcher.DispatchImportAsync(row, ct);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled exception importing row {RowId} (entityType={EntityType})",
                row.Id.Value, row.EntityType);
            result = ImportResult.Failure($"Unexpected error: {ex.Message}");
        }

        var now = timeProvider.GetUtcNow();
        if (result.IsSuccess)
            await rowProcessor.CompleteAsync(row.Id, now, ct);
        else
            await rowProcessor.FailAsync(row.Id, result.ErrorMessage!, now, ct);
    }
}
