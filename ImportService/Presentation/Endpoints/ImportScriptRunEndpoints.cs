using ImportService.Application.Abstractions.Scripts;
using ImportService.Application.Commands.CancelImportScriptRun;
using ImportService.Application.Commands.ClearScriptRunItems;
using ImportService.Application.Commands.InvokeImportScript;
using ImportService.Application.Dispatchers;
using ImportService.Application.Queries.GetImportScriptRun;
using ImportService.Application.Queries.GetImportScriptRunItems;
using ImportService.Application.Queries.ListImportScriptRuns;
using ImportService.Domain.Enums;
using ImportService.Domain.ValueObjects;
using ImportService.Presentation.Extensions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace ImportService.Presentation.Endpoints;

public static class ImportScriptRunEndpoints
{
    public static IEndpointRouteBuilder MapImportScriptRunEndpoints(this IEndpointRouteBuilder app)
    {
        var runsGroup = app.MapGroup("/import/scripts/runs");

        // GET /import/scripts/runs — List runs
        runsGroup.MapGet("/", ListRunsAsync);

        // GET /import/scripts/runs/{runId} — Run detail
        runsGroup.MapGet("/{runId:guid}", GetRunAsync);

        // POST /import/scripts/runs/{runId}/cancel — Request cancellation
        runsGroup.MapPost("/{runId:guid}/cancel", CancelRunAsync);

        // GET /import/scripts/runs/{runId}/items — Per-item history
        runsGroup.MapGet("/{runId:guid}/items", GetRunItemsAsync);

        // DELETE /import/scripts/runs/{runId}/items — Prune item rows
        runsGroup.MapDelete("/{runId:guid}/items", ClearRunItemsAsync);

        // POST /import/scripts/{scriptId}/runs — Invoke script
        // Registered on the root group to avoid ambiguity with /import/scripts/runs
        app.MapPost("/import/scripts/{scriptId}/runs", InvokeAsync);

        return app;
    }

    private static async Task<IResult> ListRunsAsync(
        IQueryDispatcher dispatcher,
        string? scriptId,
        string? status,
        int page,
        int pageSize,
        CancellationToken ct)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 200);

        if (status is not null && !Enum.TryParse<ImportScriptRunStatus>(status, ignoreCase: true, out _))
            return Results.BadRequest(new { error = $"Unknown status: '{status}'." });

        var query = new ListImportScriptRunsQuery(scriptId, status, page, pageSize);
        var result = await dispatcher.DispatchAsync(query, ct);
        return result.ToHttpResult(Results.Ok);
    }

    private static async Task<IResult> GetRunAsync(
        Guid runId,
        IQueryDispatcher dispatcher,
        CancellationToken ct)
    {
        var query = new GetImportScriptRunQuery(ImportScriptRunId.From(runId));
        var result = await dispatcher.DispatchAsync(query, ct);
        return result.ToHttpResult(Results.Ok);
    }

    private static async Task<IResult> CancelRunAsync(
        Guid runId,
        ICommandDispatcher dispatcher,
        CancellationToken ct)
    {
        var command = new CancelImportScriptRunCommand(ImportScriptRunId.From(runId));
        var result = await dispatcher.DispatchAsync(command, ct);
        return result.ToHttpResult(Results.NoContent());
    }

    private static async Task<IResult> GetRunItemsAsync(
        Guid runId,
        IQueryDispatcher dispatcher,
        bool? succeeded,
        int? stepIndex,
        int page,
        int pageSize,
        CancellationToken ct)
    {
        page     = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 200);

        var query = new GetImportScriptRunItemsQuery(
            ImportScriptRunId.From(runId), succeeded, stepIndex, page, pageSize);
        var result = await dispatcher.DispatchAsync(query, ct);
        return result.ToHttpResult(Results.Ok);
    }

    private static async Task<IResult> ClearRunItemsAsync(
        Guid runId,
        ICommandDispatcher dispatcher,
        bool? succeeded,
        CancellationToken ct)
    {
        var command = new ClearScriptRunItemsCommand(ImportScriptRunId.From(runId), succeeded);
        var result = await dispatcher.DispatchAsync(command, ct);
        return result.ToHttpResult(Results.NoContent());
    }

    private record InvokeScriptRequest(
        IReadOnlyDictionary<string, string>? Parameters,
        InvokeScriptConfigurationRequest? Configuration);

    private record InvokeScriptConfigurationRequest(
        string? ConflictMode,
        string? FailureMode);

    private static async Task<IResult> InvokeAsync(
        string scriptId,
        InvokeScriptRequest body,
        ICommandDispatcher dispatcher,
        CancellationToken ct)
    {
        var parsedConflictMode = ConflictMode.SkipExisting;
        if (body.Configuration?.ConflictMode is not null &&
            !Enum.TryParse<ConflictMode>(body.Configuration.ConflictMode, ignoreCase: true, out parsedConflictMode))
            return Results.BadRequest(new { error = $"Unknown conflictMode: '{body.Configuration.ConflictMode}'." });

        var parsedFailureMode = FailureMode.ContinueOnError;
        if (body.Configuration?.FailureMode is not null &&
            !Enum.TryParse<FailureMode>(body.Configuration.FailureMode, ignoreCase: true, out parsedFailureMode))
            return Results.BadRequest(new { error = $"Unknown failureMode: '{body.Configuration.FailureMode}'." });

        var configuration = new ScriptRunConfiguration(parsedConflictMode, parsedFailureMode);
        var parameters = body.Parameters ?? new Dictionary<string, string>();

        var command = new InvokeImportScriptCommand(scriptId, parameters, configuration);
        var result = await dispatcher.DispatchAsync(command, ct);
        return result.ToHttpResult(runId => Results.Ok(new { runId = runId.Value }));
    }
}
