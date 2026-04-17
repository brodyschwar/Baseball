using ImportService.Presentation.Endpoints;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

namespace ImportService.Presentation;

public static class DependencyInjection
{
    public static IServiceCollection AddPresentation(this IServiceCollection services)
    {
        services.AddAuthentication();
        services.AddAuthorization();
        return services;
    }

    public static WebApplication MapPresentation(this WebApplication app)
    {
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapImportJobEndpoints();
        app.MapImportScriptEndpoints();
        app.MapImportScriptRunEndpoints();
        app.MapImportScriptStreamEndpoints();
        return app;
    }
}
