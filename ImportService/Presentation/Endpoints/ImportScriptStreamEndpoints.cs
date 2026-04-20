using System.Text.Json;
using ImportService.Application.Abstractions.Repositories;
using ImportService.Application.Abstractions.Scripts;
using ImportService.Domain.Enums;
using ImportService.Domain.ValueObjects;
using ImportService.Infrastructure.Scripts;

namespace ImportService.Presentation.Endpoints;

public static class ImportScriptStreamEndpoints
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    public static IEndpointRouteBuilder MapImportScriptStreamEndpoints(this IEndpointRouteBuilder app)
    {
        // GET /import/scripts/runs/{runId}/stream — SSE event stream. No auth.
        app.MapGet("/import/scripts/runs/{runId:guid}/stream", StreamAsync);
        return app;
    }

    private static async Task StreamAsync(
        Guid runId,
        HttpContext httpContext,
        ImportScriptRunChannelRegistry channelRegistry,
        IImportScriptRunRepository runRepository,
        CancellationToken ct)
    {
        var runIdTyped = ImportScriptRunId.From(runId);
        var channel = channelRegistry.TryGet(runIdTyped);

        if (channel is null)
        {
            // No live channel — either the run is terminal or hasn't started yet.
            var runResult = await runRepository.GetByIdAsync(runIdTyped, ct);
            if (runResult.IsError)
            {
                httpContext.Response.StatusCode = StatusCodes.Status404NotFound;
                return;
            }

            var run = runResult.Value;
            SetSseHeaders(httpContext);

            switch (run.Status)
            {
                case ImportScriptRunStatus.Completed:
                {
                    var durationMs = run.StartedAt.HasValue && run.CompletedAt.HasValue
                        ? (long)(run.CompletedAt.Value - run.StartedAt.Value).TotalMilliseconds
                        : 0;
                    await WriteFrameAsync(httpContext, "completed", new
                    {
                        status = "Completed",
                        succeededItems = run.SucceededItems,
                        failedItems = run.FailedItems,
                        durationMs,
                    }, ct);
                    break;
                }
                case ImportScriptRunStatus.Failed:
                    await WriteFrameAsync(httpContext, "failed", new
                    {
                        errorMessage = run.ErrorMessage ?? "Run failed.",
                    }, ct);
                    break;

                case ImportScriptRunStatus.Cancelled:
                    await WriteFrameAsync(httpContext, "failed", new
                    {
                        errorMessage = "Run was cancelled.",
                    }, ct);
                    break;

                default:
                    // Pending or Running but channel not yet registered — tell the client to retry.
                    await httpContext.Response.WriteAsync("retry: 2000\n\n", ct);
                    await httpContext.Response.Body.FlushAsync(ct);
                    break;
            }

            return;
        }

        // Live channel found — drain it, writing each event as an SSE frame.
        SetSseHeaders(httpContext);

        await foreach (var evt in channel.Reader.ReadAllAsync(ct))
        {
            await WriteEventAsync(httpContext, evt, ct);
        }
    }

    private static void SetSseHeaders(HttpContext httpContext)
    {
        httpContext.Response.ContentType = "text/event-stream";
        httpContext.Response.Headers.CacheControl = "no-cache";
        httpContext.Response.Headers["X-Accel-Buffering"] = "no";
    }

    private static Task WriteEventAsync(HttpContext httpContext, ImportScriptProgressEvent evt, CancellationToken ct) =>
        evt switch
        {
            ProgressEvent e => WriteFrameAsync(httpContext, "progress", new
            {
                e.ProcessedItems,
                e.TotalItems,
                e.SucceededItems,
                e.FailedItems,
                e.CurrentStep,
            }, ct),

            StepStartedEvent e => WriteFrameAsync(httpContext, "step-started", new
            {
                e.StepName,
                e.StepIndex,
            }, ct),

            StepCompletedEvent e => WriteFrameAsync(httpContext, "step-completed", new
            {
                e.StepName,
                e.StepIndex,
                e.Succeeded,
                e.Failed,
                e.DurationMs,
            }, ct),

            MessageEvent e => WriteFrameAsync(httpContext, "message", new
            {
                e.Text,
            }, ct),

            RunCompletedEvent e => WriteFrameAsync(httpContext, "completed", new
            {
                status = "Completed",
                e.SucceededItems,
                e.FailedItems,
                e.DurationMs,
            }, ct),

            RunFailedEvent e => WriteFrameAsync(httpContext, "failed", new
            {
                e.ErrorMessage,
            }, ct),

            ItemFailedEvent e => WriteFrameAsync(httpContext, "item-failed", new
            {
                e.StepIndex,
                e.ExternalId,
                e.ErrorMessage,
            }, ct),

            _ => Task.CompletedTask,
        };

    private static async Task WriteFrameAsync(HttpContext httpContext, string eventName, object data, CancellationToken ct)
    {
        var json = JsonSerializer.Serialize(data, JsonOptions).ReplaceLineEndings("\\n");
        await httpContext.Response.WriteAsync($"event: {eventName}\ndata: {json}\n\n", ct);
        await httpContext.Response.Body.FlushAsync(ct);
    }
}
