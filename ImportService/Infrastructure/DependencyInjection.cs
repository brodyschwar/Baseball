using ImportService.Application.Abstractions.Contexts;
using ImportService.Application.Abstractions.Importing;
using ImportService.Application.Abstractions.Parsing;
using ImportService.Application.Abstractions.Pipeline;
using ImportService.Application.Abstractions.Repositories;
using ImportService.Application.Abstractions.Scripts;
using ImportService.Domain.ImportJob;
using ImportService.Domain.ImportRow;
using ImportService.Domain.ImportScriptRun;
using ImportService.Domain.ValueObjects;
using ImportService.Infrastructure.Abstractions;
using ImportService.Infrastructure.Abstractions.Mapping;
using ImportService.Infrastructure.BackgroundServices;
using ImportService.Infrastructure.Importing;
using ImportService.Infrastructure.Parsing;
using ImportService.Infrastructure.Parsing.Retrosheet;
using ImportService.Infrastructure.Persistence;
using ImportService.Infrastructure.Persistence.Mappers;
using ImportService.Infrastructure.Persistence.PersistenceModels;
using ImportService.Infrastructure.Pipeline;
using ImportService.Infrastructure.Pipeline.League;
using ImportService.Infrastructure.Repositories;
using ImportService.Infrastructure.Scripts;
using ImportService.Infrastructure.Scripts.Definitions.SlowCounterScript;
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
        services.AddSingleton<IMapper<ImportScriptRun, ImportScriptRunPersistenceModel>, ImportScriptRunMapper>();
        services.AddSingleton<IRehydrator<ImportScriptRunPersistenceModel, ImportScriptRun>, ImportScriptRunRehydrator>();

        // ── Repositories ───────────────────────────────────────────────────────
        services.AddScoped<ImportJobRepository>();
        services.AddScoped<IImportJobRepository>(sp => sp.GetRequiredService<ImportJobRepository>());
        services.AddScoped<IRepository<ImportJob, ImportJobId>>(sp => sp.GetRequiredService<ImportJobRepository>());
        services.AddScoped<IPersistenceSynchronizer>(sp => sp.GetRequiredService<ImportJobRepository>());

        services.AddScoped<ImportRowRepository>();
        services.AddScoped<IImportRowRepository>(sp => sp.GetRequiredService<ImportRowRepository>());
        services.AddScoped<IRepository<ImportRow, ImportRowId>>(sp => sp.GetRequiredService<ImportRowRepository>());
        services.AddScoped<IPersistenceSynchronizer>(sp => sp.GetRequiredService<ImportRowRepository>());

        services.AddScoped<ImportScriptRunRepository>();
        services.AddScoped<IImportScriptRunRepository>(sp => sp.GetRequiredService<ImportScriptRunRepository>());
        services.AddScoped<IRepository<ImportScriptRun, ImportScriptRunId>>(sp => sp.GetRequiredService<ImportScriptRunRepository>());
        services.AddScoped<IPersistenceSynchronizer>(sp => sp.GetRequiredService<ImportScriptRunRepository>());

        // ── Unit of Work ───────────────────────────────────────────────────────
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        // ── Parsing ────────────────────────────────────────────────────────────
        services.AddSingleton<RetrosheetLeagueParser>();
        services.AddSingleton<ICsvParser<object>>(sp => sp.GetRequiredService<RetrosheetLeagueParser>());

        services.AddSingleton<RetrosheetConferenceParser>();
        services.AddSingleton<ICsvParser<object>>(sp => sp.GetRequiredService<RetrosheetConferenceParser>());

        services.AddSingleton<RetrosheetDivisionParser>();
        services.AddSingleton<ICsvParser<object>>(sp => sp.GetRequiredService<RetrosheetDivisionParser>());

        services.AddSingleton<ICsvParserFactory, CsvParserFactory>();

        // ── Importing ──────────────────────────────────────────────────────────
        services.AddScoped<IImportRowProcessor, ImportRowProcessor>();
        services.AddScoped<IImportJobProcessor, ImportJobProcessor>();

        // ── ETL Pipeline ───────────────────────────────────────────────────────
        // Each pipeline is registered as both its concrete type and IPipelineDispatchEntry
        // so ImportPipelineDispatcher can resolve all entries via IEnumerable<IPipelineDispatchEntry>.
        services.AddSingleton<LeagueImportPipeline>();
        services.AddSingleton<IImportPipeline<Application.RowDtos.LeagueRowDto>>(
            sp => sp.GetRequiredService<LeagueImportPipeline>());
        services.AddSingleton<IPipelineDispatchEntry>(
            sp => new PipelineDispatchEntry<Application.RowDtos.LeagueRowDto>(
                sp.GetRequiredService<LeagueImportPipeline>()));

        services.AddSingleton<ConferenceImportPipeline>();
        services.AddSingleton<IImportPipeline<Application.RowDtos.ConferenceRowDto>>(
            sp => sp.GetRequiredService<ConferenceImportPipeline>());
        services.AddSingleton<IPipelineDispatchEntry>(
            sp => new PipelineDispatchEntry<Application.RowDtos.ConferenceRowDto>(
                sp.GetRequiredService<ConferenceImportPipeline>()));

        services.AddSingleton<DivisionImportPipeline>();
        services.AddSingleton<IImportPipeline<Application.RowDtos.DivisionRowDto>>(
            sp => sp.GetRequiredService<DivisionImportPipeline>());
        services.AddSingleton<IPipelineDispatchEntry>(
            sp => new PipelineDispatchEntry<Application.RowDtos.DivisionRowDto>(
                sp.GetRequiredService<DivisionImportPipeline>()));

        services.AddSingleton<IImportPipelineDispatcher>(sp =>
            new ImportPipelineDispatcher(sp.GetServices<IPipelineDispatchEntry>()));

        // ── Scripts Infrastructure ─────────────────────────────────────────────
        // IImportScript implementations are registered individually as the interface
        // so IEnumerable<IImportScript> resolves all of them for the registry.
        services.AddSingleton<IImportScript, SlowCounterScript>();

        services.AddSingleton<IImportScriptRegistry, ImportScriptRegistry>();
        services.AddSingleton<IParameterValidator, ParameterValidator>();
        services.AddSingleton<ImportScriptRunChannelRegistry>();

        // ── Background Services ────────────────────────────────────────────────
        services.Configure<ImportPollingOptions>(configuration.GetSection("ImportPolling"));
        services.AddHostedService<ImportPollingWorker>();

        services.Configure<ImportScriptRunnerOptions>(configuration.GetSection("ImportScriptRunner"));
        services.AddHostedService<ImportScriptRunner>();

        return services;
    }
}
