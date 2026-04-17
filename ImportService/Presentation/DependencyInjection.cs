using ImportService.Presentation.Endpoints;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

namespace ImportService.Presentation;

public static class DependencyInjection
{
    public static IServiceCollection AddPresentation(this IServiceCollection services)
    {
        // Auth deferred — mechanism (JWT bearer or API key) not yet decided.
        return services;
    }

    public static WebApplication MapPresentation(this WebApplication app)
    {
        app.MapImportJobEndpoints();
        app.MapImportScriptEndpoints();
        app.MapImportScriptRunEndpoints();
        app.MapImportScriptStreamEndpoints();
        return app;
    }
}
