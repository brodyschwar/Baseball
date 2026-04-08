using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace TeamService.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // Single shared system clock — handlers that need a clock take TimeProvider
        // and tests substitute a FakeTimeProvider.
        services.TryAddSingleton(TimeProvider.System);

        return services;
    }
}
