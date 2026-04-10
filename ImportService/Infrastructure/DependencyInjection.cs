using ImportService.Application.Abstractions.Contexts;
using ImportService.Application.Abstractions.Importing;
using ImportService.Application.Abstractions.Parsing;
using ImportService.Application.Abstractions.Repositories;
using ImportService.Application.RowDtos;
using ImportService.Domain.ImportJob;
using ImportService.Domain.ImportRow;
using ImportService.Domain.ValueObjects;
using ImportService.Infrastructure.Abstractions;
using ImportService.Infrastructure.Abstractions.Mapping;
using ImportService.Infrastructure.BackgroundServices;
using ImportService.Infrastructure.Importing;
using ImportService.Infrastructure.Importing.League;
using ImportService.Infrastructure.Parsing;
using ImportService.Infrastructure.Parsing.Retrosheet;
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

        // ── Parsing ────────────────────────────────────────────────────────────
        // Parsers are registered as ICsvParser<object> — ICsvParser<TDto> is covariant (out TDto)
        // so ICsvParser<LeagueRowDto> is assignment-compatible with ICsvParser<object>.
        services.AddSingleton<RetrosheetLeagueParser>();
        services.AddSingleton<ICsvParser<object>>(sp => sp.GetRequiredService<RetrosheetLeagueParser>());

        services.AddSingleton<RetrosheetConferenceParser>();
        services.AddSingleton<ICsvParser<object>>(sp => sp.GetRequiredService<RetrosheetConferenceParser>());

        services.AddSingleton<RetrosheetDivisionParser>();
        services.AddSingleton<ICsvParser<object>>(sp => sp.GetRequiredService<RetrosheetDivisionParser>());

        services.AddSingleton<ICsvParserFactory, CsvParserFactory>();

        // ── Importing ──────────────────────────────────────────────────────────
        // Importers are registered as IEntityImporter (the non-generic marker interface).
        // EntityImporterDispatcher resolves them by EntityType.
        services.AddSingleton<LeagueImporter>();
        services.AddSingleton<IEntityImporter>(sp => sp.GetRequiredService<LeagueImporter>());

        services.AddSingleton<ConferenceImporter>();
        services.AddSingleton<IEntityImporter>(sp => sp.GetRequiredService<ConferenceImporter>());

        services.AddSingleton<DivisionImporter>();
        services.AddSingleton<IEntityImporter>(sp => sp.GetRequiredService<DivisionImporter>());

        services.AddSingleton<IEntityImporterDispatcher, EntityImporterDispatcher>();

        services.AddScoped<IImportRowProcessor, ImportRowProcessor>();
        services.AddScoped<IImportJobProcessor, ImportJobProcessor>();

        // ── Background Services ────────────────────────────────────────────────
        services.Configure<ImportPollingOptions>(configuration.GetSection("ImportPolling"));
        services.AddHostedService<ImportPollingWorker>();

        return services;
    }
}
