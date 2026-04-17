using ImportService.Application.Commands.RetryFailedRows;
using ImportService.Application.Commands.UploadImportFile;
using ImportService.Application.Dispatchers;
using ImportService.Application.Queries.GetImportJob;
using ImportService.Application.Queries.GetImportJobRows;
using ImportService.Domain.Enums;
using ImportService.Domain.ValueObjects;
using ImportService.Presentation.Extensions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace ImportService.Presentation.Endpoints;

public static class ImportJobEndpoints
{
    public static IEndpointRouteBuilder MapImportJobEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/import/jobs");

        // POST /import/jobs — Upload CSV file
        group.MapPost("/", UploadAsync)
            .DisableAntiforgery();

        // GET /import/jobs/{id} — Job status + summary counts
        group.MapGet("/{id:guid}", GetJobAsync);

        // GET /import/jobs/{id}/rows — Paginated rows
        group.MapGet("/{id:guid}/rows", GetRowsAsync);

        // POST /import/jobs/{id}/retry — Retry failed rows
        group.MapPost("/{id:guid}/retry", RetryAsync);

        return app;
    }

    private static readonly HashSet<string> AllowedCsvContentTypes =
        ["text/csv", "application/csv", "text/plain"];

    private static async Task<IResult> UploadAsync(
        IFormFile file,
        [Microsoft.AspNetCore.Mvc.FromForm] string entityType,
        [Microsoft.AspNetCore.Mvc.FromForm] string source,
        [Microsoft.AspNetCore.Mvc.FromForm] string? conflictMode,
        [Microsoft.AspNetCore.Mvc.FromForm] string? failureMode,
        [Microsoft.AspNetCore.Mvc.FromForm] bool allOrNothing,
        ICommandDispatcher dispatcher,
        CancellationToken ct)
    {
        var contentType = file.ContentType?.Split(';')[0].Trim().ToLowerInvariant();
        if (contentType is null || !AllowedCsvContentTypes.Contains(contentType))
            return Results.BadRequest(new { error = "File must be a CSV (content-type: text/csv, application/csv, or text/plain)." });

        if (!Enum.TryParse<EntityType>(entityType, ignoreCase: true, out var parsedEntityType))
            return Results.BadRequest(new { error = $"Unknown entityType: '{entityType}'." });

        if (!Enum.TryParse<ImportSource>(source, ignoreCase: true, out var parsedSource))
            return Results.BadRequest(new { error = $"Unknown source: '{source}'." });

        var parsedConflictMode = ConflictMode.SkipExisting;
        if (conflictMode is not null && !Enum.TryParse<ConflictMode>(conflictMode, ignoreCase: true, out parsedConflictMode))
            return Results.BadRequest(new { error = $"Unknown conflictMode: '{conflictMode}'." });

        var parsedFailureMode = FailureMode.ContinueOnError;
        if (failureMode is not null && !Enum.TryParse<FailureMode>(failureMode, ignoreCase: true, out parsedFailureMode))
            return Results.BadRequest(new { error = $"Unknown failureMode: '{failureMode}'." });

        await using var stream = file.OpenReadStream();
        var command = new UploadImportFileCommand(
            file.FileName, parsedEntityType, parsedSource, stream,
            parsedConflictMode, parsedFailureMode, allOrNothing);

        var result = await dispatcher.DispatchAsync(command, ct);
        return result.ToHttpResult(jobId => Results.Ok(new { importJobId = jobId.Value }));
    }

    private static async Task<IResult> GetJobAsync(
        Guid id,
        IQueryDispatcher dispatcher,
        CancellationToken ct)
    {
        var query = new GetImportJobQuery(ImportJobId.From(id));
        var result = await dispatcher.DispatchAsync(query, ct);
        return result.ToHttpResult(Results.Ok);
    }

    private static async Task<IResult> GetRowsAsync(
        Guid id,
        IQueryDispatcher dispatcher,
        string? status,
        int page,
        int pageSize,
        CancellationToken ct)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 200);

        ImportRowStatus? parsedStatus = null;
        if (status is not null)
        {
            if (!Enum.TryParse<ImportRowStatus>(status, ignoreCase: true, out var s))
                return Results.BadRequest(new { error = $"Unknown status: '{status}'." });
            parsedStatus = s;
        }

        var query = new GetImportJobRowsQuery(ImportJobId.From(id), parsedStatus, page, pageSize);
        var result = await dispatcher.DispatchAsync(query, ct);
        return result.ToHttpResult(Results.Ok);
    }

    private static async Task<IResult> RetryAsync(
        Guid id,
        ICommandDispatcher dispatcher,
        CancellationToken ct)
    {
        var command = new RetryFailedRowsCommand(ImportJobId.From(id));
        var result = await dispatcher.DispatchAsync(command, ct);
        return result.ToHttpResult(Results.NoContent());
    }
}
