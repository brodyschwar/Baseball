using ImportService.Application.Dispatchers;
using ImportService.Application.Queries.GetImportScript;
using ImportService.Application.Queries.ListImportScripts;
using ImportService.Presentation.Extensions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace ImportService.Presentation.Endpoints;

public static class ImportScriptEndpoints
{
    public static IEndpointRouteBuilder MapImportScriptEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/import/scripts");

        // GET /import/scripts — List all registered scripts with parameter descriptors
        group.MapGet("/", ListAsync);

        // GET /import/scripts/{scriptId} — Describe one script
        group.MapGet("/{scriptId}", GetAsync);

        return app;
    }

    private static async Task<IResult> ListAsync(
        IQueryDispatcher dispatcher,
        CancellationToken ct)
    {
        var query = new ListImportScriptsQuery();
        var result = await dispatcher.DispatchAsync(query, ct);
        return result.ToHttpResult(Results.Ok);
    }

    private static async Task<IResult> GetAsync(
        string scriptId,
        IQueryDispatcher dispatcher,
        CancellationToken ct)
    {
        var query = new GetImportScriptQuery(scriptId);
        var result = await dispatcher.DispatchAsync(query, ct);
        return result.ToHttpResult(Results.Ok);
    }
}
