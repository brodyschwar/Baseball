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
using ImportService.Infrastructure.Persistence;
using ImportService.Infrastructure.Persistence.Mappers;
using ImportService.Infrastructure.Persistence.PersistenceModels;
using ImportService.Infrastructure.Pipeline;
using ImportService.Infrastructure.Repositories;
using Baseball.Contracts.Player.V1;
using Baseball.Contracts.Stadium.V1;
using Baseball.Contracts.Team.V1;
using ImportService.Application.RowDtos;
using ImportService.Infrastructure.Parsing.MlbStatsApi.Teams;
using ImportService.Infrastructure.Pipeline.Team;
using ImportService.Infrastructure.ExternalApis.MlbStatsApi;
using ImportService.Infrastructure.Scripts;
using ImportService.Infrastructure.Scripts.Definitions.MlbStatsApiPlayers;
using ImportService.Infrastructure.Scripts.Definitions.SeamheadsStadium;
using ImportService.Infrastructure.Scripts.Definitions.SlowCounterScript;
using Microsoft.EntityFrameworkCore;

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

        services.AddScoped<IImportScriptRunItemRepository, ImportScriptRunItemRepository>();

        // ── Unit of Work ───────────────────────────────────────────────────────
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        // ── Parsing ────────────────────────────────────────────────────────────
        services.AddSingleton<ICsvParserFactory, CsvParserFactory>();
        services.AddSingleton<ICsvParser<object>>(new TeamCsvParser());

        // ── Importing ──────────────────────────────────────────────────────────
        services.AddScoped<IImportRowProcessor, ImportRowProcessor>();
        services.AddScoped<IImportJobProcessor, ImportJobProcessor>();

        // ── ETL Pipeline ───────────────────────────────────────────────────────
        // Each pipeline is registered as both its concrete type and IPipelineDispatchEntry
        // so ImportPipelineDispatcher can resolve all entries via IEnumerable<IPipelineDispatchEntry>.
        services.AddSingleton<IImportPipelineDispatcher>(sp =>
            new ImportPipelineDispatcher(sp.GetServices<IPipelineDispatchEntry>()));

        services.AddScoped<TeamImportPipeline>();
        services.AddScoped<IPipelineDispatchEntry>(sp =>
            new PipelineDispatchEntry<TeamRowDto>(sp.GetRequiredService<TeamImportPipeline>()));

        // ── gRPC clients ───────────────────────────────────────────────────────
        var playerGrpcAddress = configuration["ServiceEndpoints:PlayerService"]
            ?? "http://localhost:5200";

        services.AddGrpcClient<PlayerCommandService.PlayerCommandServiceClient>(o =>
            o.Address = new Uri(playerGrpcAddress));
        services.AddGrpcClient<PlayerQueryService.PlayerQueryServiceClient>(o =>
            o.Address = new Uri(playerGrpcAddress));

        var stadiumGrpcAddress = configuration["ServiceEndpoints:StadiumService"]
            ?? "http://localhost:5400";

        services.AddGrpcClient<StadiumCommandService.StadiumCommandServiceClient>(o =>
            o.Address = new Uri(stadiumGrpcAddress));
        services.AddGrpcClient<StadiumQueryService.StadiumQueryServiceClient>(o =>
            o.Address = new Uri(stadiumGrpcAddress));

        var teamGrpcAddress = configuration["ServiceEndpoints:TeamService"]
            ?? "http://localhost:5300";

        services.AddGrpcClient<TeamCommandService.TeamCommandServiceClient>(o =>
            o.Address = new Uri(teamGrpcAddress));
        services.AddGrpcClient<TeamQueryService.TeamQueryServiceClient>(o =>
            o.Address = new Uri(teamGrpcAddress));

        // ── External API HTTP clients ──────────────────────────────────────────
        var mlbStatsApiBaseUrl = configuration["ExternalApis:MlbStatsApi:BaseUrl"]
            ?? "https://statsapi.mlb.com";

        services.AddHttpClient<MlbStatsApiClient>(c =>
            c.BaseAddress = new Uri(mlbStatsApiBaseUrl));

        // ── Scripts Infrastructure ─────────────────────────────────────────────
        // IImportScript implementations are registered individually as the interface
        // so IEnumerable<IImportScript> resolves all of them for the registry.
        services.AddSingleton<IImportScript, SlowCounterScript>();
        services.AddSingleton<IImportScript, SeamheadsStadiumScript>();
        services.AddSingleton<IImportScript, MlbStatsApiPlayersScript>();

        services.AddSingleton<IImportScriptRegistry, ImportScriptRegistry>();
        services.AddSingleton<IParameterValidator, ParameterValidator>();
        services.AddSingleton<ImportScriptRunChannelRegistry>();
        services.AddSingleton<ImportScriptCancellationRegistry>();
        services.AddSingleton<IImportScriptCancellationRegistry>(sp =>
            sp.GetRequiredService<ImportScriptCancellationRegistry>());

        // ── Background Services ────────────────────────────────────────────────
        services.Configure<ImportPollingOptions>(configuration.GetSection("ImportPolling"));
        services.AddHostedService<ImportPollingWorker>();

        services.Configure<ImportScriptRunnerOptions>(configuration.GetSection("ImportScriptRunner"));
        services.AddHostedService<ImportScriptRunner>();

        return services;
    }
}
