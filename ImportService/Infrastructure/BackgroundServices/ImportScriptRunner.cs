using ImportService.Application.Abstractions.Repositories;
using ImportService.Application.Abstractions.Scripts;
using ImportService.Domain.Enums;
using ImportService.Domain.ImportScriptRun;
using ImportService.Infrastructure.Scripts;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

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

        var repository = sp.GetRequiredService<IImportScriptRunRepository>();
        var unitOfWork = sp.GetRequiredService<IUnitOfWork>();
        var registry   = sp.GetRequiredService<IImportScriptRegistry>();
        var validator  = sp.GetRequiredService<IParameterValidator>();
        var time       = sp.GetRequiredService<TimeProvider>();

        var run = await repository.GetNextPendingAsync(ct);
        if (run is null) return;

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
        var channel = channelRegistry.Register(run.Id);
        try
        {
            var configuration = new ScriptRunConfiguration(run.ConflictMode, run.FailureMode);
            var reporter = new RunProgressReporter(run, channel.Writer, time, unitOfWork, options.Value, runReporterLogger);
            var bag = new ScriptDataBag();
            var context = script.CreateContext(run.Id, parameters, configuration, bag, reporter);

            run.MarkStarted(time);
            await unitOfWork.CommitAsync(ct);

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

                try
                {
                    await step.ExecuteAsync(context, ct);
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Step '{StepName}' of script {ScriptId} threw an unhandled exception",
                        step.Name, run.ScriptId);

                    var completedAt = time.GetUtcNow();
                    run.CompleteStep(i, completedAt, StepStatus.Failed, ex.Message);
                    await unitOfWork.CommitAsync(ct);
                    await FailRunAsync(run, $"Step '{step.Name}' threw: {ex.Message}",
                        channel, repository, unitOfWork, time, ct);
                    failed = true;
                    break;
                }

                var stepCompleted = time.GetUtcNow();
                run.CompleteStep(i, stepCompleted, StepStatus.Completed);

                var stepResult = run.StepResults[i];
                var durationMs = (long)(stepCompleted - stepResult.StartedAt).TotalMilliseconds;
                await channel.Writer.WriteAsync(
                    new StepCompletedEvent(run.Id, stepCompleted, i, step.Name,
                        stepResult.Succeeded, stepResult.Failed, durationMs), ct);

                await unitOfWork.CommitAsync(ct);

                if (configuration.FailureMode == FailureMode.StopOnFirstFailure && run.FailedItems > 0)
                {
                    await FailRunAsync(run, "StopOnFirstFailure triggered after step completed with failures.",
                        channel, repository, unitOfWork, time, ct);
                    failed = true;
                    break;
                }
            }

            if (!failed)
            {
                run.MarkCompleted(time);
                await unitOfWork.CommitAsync(ct);

                var completedAt = run.CompletedAt ?? time.GetUtcNow();
                var startedAt   = run.StartedAt   ?? completedAt;
                var durationMs  = (long)(completedAt - startedAt).TotalMilliseconds;

                await channel.Writer.WriteAsync(
                    new RunCompletedEvent(run.Id, completedAt, run.SucceededItems, run.FailedItems, durationMs), ct);
            }
        }
        finally
        {
            // Guarantee the channel is completed and the registry entry is removed even if
            // FailRunAsync itself throws (e.g. its WriteAsync fails on a disconnected client).
            channel.Writer.TryComplete();
            channelRegistry.Unregister(run.Id);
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
        logger.LogWarning("Script run {RunId} failed before start: {Reason}", run.Id.Value, reason);

        // Transition: Pending → Running → Failed (domain requires Running for MarkFailed).
        run.MarkStarted(time);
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
