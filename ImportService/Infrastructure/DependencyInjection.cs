using ImportService.Application.Abstractions.Contexts;
using ImportService.Application.Abstractions.Repositories;
using ImportService.Application.Abstractions.Importing;
using ImportService.Domain.ImportJob;
using ImportService.Domain.ImportRow;
using ImportService.Domain.ValueObjects;
using ImportService.Infrastructure.Abstractions;
using ImportService.Infrastructure.Abstractions.Mapping;
using ImportService.Infrastructure.Persistence;
using ImportService.Infrastructure.Persistence.Mappers;
using ImportService.Infrastructure.Persistence.PersistenceModels;
using ImportService.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ImportService.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // ── Persistence ────────────────────────────────────────────────────────
        services.AddDbContext<ImportDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("DefaultConnection")));

        services.AddScoped<IImportDbContext>(sp => sp.GetRequiredService<ImportDbContext>());
        services.AddScoped<IImportDbQueryContext>(sp => sp.GetRequiredService<ImportDbContext>());
        services.AddScoped<IImportWriteDbContext>(sp => sp.GetRequiredService<ImportDbContext>());

        // ── Mapping ────────────────────────────────────────────────────────────
        services.AddSingleton<IMapper<ImportJob, ImportJobPersistenceModel>, ImportJobMapper>();
        services.AddSingleton<IRehydrator<ImportJobPersistenceModel, ImportJob>, ImportJobRehydrator>();
        services.AddSingleton<IMapper<ImportRow, ImportRowPersistenceModel>, ImportRowMapper>();
        services.AddSingleton<IRehydrator<ImportRowPersistenceModel, ImportRow>, ImportRowRehydrator>();

        // ── Repositories ───────────────────────────────────────────────────────
        services.AddScoped<ImportJobRepository>();
        services.AddScoped<IImportJobRepository>(sp => sp.GetRequiredService<ImportJobRepository>());
        services.AddScoped<IRepository<ImportJob, ImportJobId>>(sp => sp.GetRequiredService<ImportJobRepository>());
        services.AddScoped<IPersistenceSynchronizer>(sp => sp.GetRequiredService<ImportJobRepository>());

        services.AddScoped<ImportRowRepository>();
        services.AddScoped<IImportRowRepository>(sp => sp.GetRequiredService<ImportRowRepository>());
        services.AddScoped<IRepository<ImportRow, ImportRowId>>(sp => sp.GetRequiredService<ImportRowRepository>());
        services.AddScoped<IPersistenceSynchronizer>(sp => sp.GetRequiredService<ImportRowRepository>());

        // ── Unit of Work ───────────────────────────────────────────────────────
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        return services;
    }
}
