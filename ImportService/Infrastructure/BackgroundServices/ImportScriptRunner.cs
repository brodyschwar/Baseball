using ImportService.Application.Abstractions.Repositories;
using ImportService.Application.Abstractions.Scripts;
using ImportService.Domain.Enums;
using ImportService.Domain.ImportScriptRun;
using ImportService.Infrastructure.Abstractions;
using ImportService.Infrastructure.Scripts;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ImportService.Domain.ValueObjects;

namespace ImportService.Infrastructure.BackgroundServices;

/// <summary>
/// Background service that polls for pending <see cref="ImportScriptRun"/> records,
/// resolves the registered <see cref="IImportScript"/>, and executes each step in order.
///
/// Only one run per script executes at a time. A second invocation while one is Running
/// remains Pending and is picked up after the current run completes.
/// </summary>
public sealed class ImportScriptRunner(
    IServiceScopeFactory scopeFactory,
    ImportScriptRunChannelRegistry channelRegistry,
    ImportScriptCancellationRegistry cancellationRegistry,
    IOptions<ImportScriptRunnerOptions> options,
    ILogger<ImportScriptRunner> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("Import script runner started (interval={Interval}s)",
            options.Value.PollingIntervalSeconds);

        await RecoverOrphanedRunsAsync(stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await PollAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Unhandled exception during script runner poll cycle");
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

        logger.LogInformation("Import script runner stopped");
    }

    private async Task PollAsync(CancellationToken ct)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var sp = scope.ServiceProvider;

        var repository   = sp.GetRequiredService<IImportScriptRunRepository>();
        var unitOfWork   = sp.GetRequiredService<IUnitOfWork>();
        var registry     = sp.GetRequiredService<IImportScriptRegistry>();
        var validator    = sp.GetRequiredService<IParameterValidator>();
        var time         = sp.GetRequiredService<TimeProvider>();
        var writeContext = sp.GetRequiredService<IImportWriteDbContext>();

        var run = await repository.GetNextPendingAsync(ct);
        if (run is null) return;

        logger.LogInformation("Script run {RunId} picked up for script {ScriptId}",
            run.Id.Value, run.ScriptId);

        // Guard: only one run per script at a time.
        if (await repository.HasRunningRunAsync(run.ScriptId, ct))
        {
            logger.LogDebug("Script {ScriptId} already has a running run; skipping pending run {RunId}",
                run.ScriptId, run.Id.Value);
            return;
        }

        if (!registry.TryGet(run.ScriptId, out var script) || script is null)
        {
            await FailRunEarlyAsync(run, $"Script '{run.ScriptId}' is not registered.",
                repository, unitOfWork, time, ct);
            return;
        }

        var parameters = DeserializeParameters(run.ParametersJson);
        var validationErrors = validator.Validate(script, parameters);
        if (validationErrors.Count > 0)
        {
            var msg = string.Join("; ", validationErrors.Select(e => $"{e.ParameterName}: {e.Message}"));
            await FailRunEarlyAsync(run, $"Parameter validation failed: {msg}",
                repository, unitOfWork, time, ct);
            return;
        }

        var runReporterLogger = sp.GetRequiredService<ILogger<RunProgressReporter>>();

        // Register the per-run CTS before MarkStarted so that TryCancel is always
        // available from the moment the run becomes Running in the DB.
        var runCts = cancellationRegistry.Register(run.Id);
        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(runCts.Token, ct);
        var runCt = linkedCts.Token;

        var channel = channelRegistry.Register(run.Id);
        try
        {
            var configuration = new ScriptRunConfiguration(run.ConflictMode, run.FailureMode);
            var reporter = new RunProgressReporter(
                run, channel.Writer, time, unitOfWork, writeContext, options.Value, runReporterLogger);
            var bag = new ScriptDataBag();
            var context = script.CreateContext(run.Id, parameters, configuration, bag, reporter);

            run.MarkStarted(time);
            await unitOfWork.CommitAsync(ct);

            logger.LogInformation("Script run {RunId} started for script {ScriptId}",
                run.Id.Value, run.ScriptId);

            IReadOnlyList<IScriptStep> steps;
            try
            {
                steps = script.BuildSteps(sp);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to build steps for script {ScriptId}", run.ScriptId);
                await FailRunAsync(run, $"Failed to build steps: {ex.Message}",
                    channel, repository, unitOfWork, time, ct);
                return;
            }

            var failed = false;
            for (var i = 0; i < steps.Count; i++)
            {
                var step = steps[i];
                var now  = time.GetUtcNow();

                run.BeginStep(i, step.Name, now);
                await channel.Writer.WriteAsync(new StepStartedEvent(run.Id, now, i, step.Name), ct);
                await unitOfWork.CommitAsync(ct);

                logger.LogDebug("Step '{StepName}' (index {StepIndex}) started in run {RunId}",
                    step.Name, i, run.Id.Value);

                try
                {
                    // Pass runCt so Task.Delay calls inside steps respond to per-run cancellation.
                    await step.ExecuteAsync(context, runCt);
                }
                catch (OperationCanceledException) when (runCts.IsCancellationRequested && !ct.IsCancellationRequested)
                {
                    // Per-run cancellation (not host shutdown). Transition to Cancelled and stop.
                    logger.LogInformation(
                        "Script run {RunId} cancelled during step '{StepName}'",
                        run.Id.Value, step.Name);

                    var cancelledAt = time.GetUtcNow();
                    run.CompleteStep(i, cancelledAt, StepStatus.Failed, "Cancelled");
                    run.MarkCancelled(time);
                    await unitOfWork.CommitAsync(ct);

                    await channel.Writer.WriteAsync(
                        new RunFailedEvent(run.Id, cancelledAt, "Run was cancelled."), ct);

                    failed = true;
                    break;
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    logger.LogError(ex,
                        "Step '{StepName}' of script {ScriptId} in run {RunId} threw an unhandled exception",
                        step.Name, run.ScriptId, run.Id.Value);

                    var completedAt = time.GetUtcNow();
                    run.CompleteStep(i, completedAt, StepStatus.Failed, ex.Message);
                    await unitOfWork.CommitAsync(ct);

                    var failReason = $"Step '{step.Name}' threw: {ex.Message}";
                    run.SetSummary(failReason);
                    await FailRunAsync(run, failReason, channel, repository, unitOfWork, time, ct);
                    failed = true;
                    break;
                }

                var stepCompleted = time.GetUtcNow();
                run.CompleteStep(i, stepCompleted, StepStatus.Completed);

                var stepResult  = run.StepResults[i];
                var durationMs  = (long)(stepCompleted - stepResult.StartedAt).TotalMilliseconds;

                logger.LogInformation(
                    "Step '{StepName}' (index {StepIndex}) completed in run {RunId}: succeeded={Succeeded} failed={Failed} duration={DurationMs}ms",
                    step.Name, i, run.Id.Value, stepResult.Succeeded, stepResult.Failed, durationMs);

                await channel.Writer.WriteAsync(
                    new StepCompletedEvent(run.Id, stepCompleted, i, step.Name,
                        stepResult.Succeeded, stepResult.Failed, durationMs), ct);

                await unitOfWork.CommitAsync(ct);

                if (configuration.FailureMode == FailureMode.StopOnFirstFailure && run.FailedItems > 0)
                {
                    var failReason = "StopOnFirstFailure triggered after step completed with failures.";
                    run.SetSummary(failReason);
                    await FailRunAsync(run, failReason, channel, repository, unitOfWork, time, ct);
                    failed = true;
                    break;
                }
            }

            if (!failed)
            {
                var completedAt = time.GetUtcNow();
                var startedAt   = run.StartedAt ?? completedAt;
                var totalMs     = (long)(completedAt - startedAt).TotalMilliseconds;
                var totalSec    = totalMs / 1000;
                var stepWord    = steps.Count == 1 ? "step" : "steps";
                run.SetSummary(
                    $"{run.SucceededItems} succeeded, {run.FailedItems} failed across {steps.Count} {stepWord} in {totalSec}s");

                run.MarkCompleted(time);
                await unitOfWork.CommitAsync(ct);

                logger.LogInformation(
                    "Script run {RunId} for script {ScriptId} completed: succeeded={Succeeded} failed={Failed} duration={DurationMs}ms",
                    run.Id.Value, run.ScriptId, run.SucceededItems, run.FailedItems, totalMs);

                await channel.Writer.WriteAsync(
                    new RunCompletedEvent(run.Id, completedAt, run.SucceededItems, run.FailedItems, totalMs), ct);
            }
        }
        finally
        {
            // Guarantee the channel and CTS are cleaned up even if the run throws mid-execution.
            channel.Writer.TryComplete();
            channelRegistry.Unregister(run.Id);
            cancellationRegistry.Unregister(run.Id);
        }
    }

    // ─── Helpers ─────────────────────────────────────────────────────────────

    /// <summary>
    /// On startup, marks any runs left in <c>Running</c> state as <c>Failed</c>.
    /// These are orphans from a previous instance that crashed mid-execution.
    /// </summary>
    private async Task RecoverOrphanedRunsAsync(CancellationToken ct)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var sp         = scope.ServiceProvider;
            var repository = sp.GetRequiredService<IImportScriptRunRepository>();
            var unitOfWork = sp.GetRequiredService<IUnitOfWork>();
            var time       = sp.GetRequiredService<TimeProvider>();

            var orphaned = await repository.GetAllRunningAsync(ct);
            if (orphaned.Count == 0) return;

            foreach (var run in orphaned)
            {
                logger.LogWarning(
                    "Recovering orphaned run {RunId} for script '{ScriptId}' — marking Failed",
                    run.Id.Value, run.ScriptId);
                run.MarkFailed("Service restarted while this run was in progress.", time);
            }

            var commitResult = await unitOfWork.CommitAsync(ct);
            if (commitResult.IsError)
                logger.LogError("Failed to persist orphan recovery: {Error}", commitResult.FirstError.Description);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Unhandled exception during orphan recovery on startup");
        }
    }

    /// <summary>Fails a run that hasn't started yet (no channel registered).</summary>
    private async Task FailRunEarlyAsync(
        ImportScriptRun run,
        string reason,
        IImportScriptRunRepository repository,
        IUnitOfWork unitOfWork,
        TimeProvider time,
        CancellationToken ct)
    {
        logger.LogWarning("Script run {RunId} for script {ScriptId} failed before start: {Reason}",
            run.Id.Value, run.ScriptId, reason);

        // Transition: Pending → Running → Failed (domain requires Running for MarkFailed).
        run.MarkStarted(time);
        run.SetSummary(reason);
        run.MarkFailed(reason, time);
        await unitOfWork.CommitAsync(ct);
    }

    /// <summary>Fails a run that is already Running and has a registered channel.</summary>
    private async Task FailRunAsync(
        ImportScriptRun run,
        string reason,
        System.Threading.Channels.Channel<ImportScriptProgressEvent> channel,
        IImportScriptRunRepository repository,
        IUnitOfWork unitOfWork,
        TimeProvider time,
        CancellationToken ct)
    {
        logger.LogWarning("Script run {RunId} for script {ScriptId} failed: {ErrorMessage}",
            run.Id.Value, run.ScriptId, reason);

        run.MarkFailed(reason, time);
        await unitOfWork.CommitAsync(ct);

        var now = time.GetUtcNow();
        await channel.Writer.WriteAsync(new RunFailedEvent(run.Id, now, reason), ct);
        channel.Writer.Complete();
        channelRegistry.Unregister(run.Id);
    }

    private static IReadOnlyDictionary<string, string> DeserializeParameters(string json)
    {
        try
        {
            return System.Text.Json.JsonSerializer
                       .Deserialize<Dictionary<string, string>>(json)
                   ?? new Dictionary<string, string>();
        }
        catch
        {
            return new Dictionary<string, string>();
        }
    }
}
