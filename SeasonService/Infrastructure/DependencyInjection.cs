using Baseball.Contracts.League.V1;
using Baseball.Contracts.Stadium.V1;
using Baseball.Contracts.Team.V1;
using Baseball.Messaging.Configuration;
using Baseball.Messaging.Extensions;
using Microsoft.EntityFrameworkCore;
using SeasonService.Application.Abstractions.Messaging;
using SeasonService.Application.Abstractions.Repositories;
using SeasonService.Application.Mappers;
using SeasonService.Application.Queries;
using SeasonService.Domain.ValueObjects;
using SeasonService.Infrastructure.Abstractions;
using SeasonService.Infrastructure.Abstractions.Mapping;
using SeasonService.Infrastructure.Abstractions.Outbox;
using SeasonService.Infrastructure.BackgroundServices;
using SeasonService.Infrastructure.Outbox;
using SeasonService.Infrastructure.Persistence;
using SeasonService.Infrastructure.Persistence.Mappers;
using SeasonService.Infrastructure.Persistence.PersistenceModels;
using SeasonService.Infrastructure.Queries;
using SeasonService.Infrastructure.Repositories;
using DivisionDetail = SeasonService.Application.Queries.DivisionDetail;
using DomainGame   = SeasonService.Domain.ScheduledGame.ScheduledGame;
using DomainSeason = SeasonService.Domain.Season.Season;

namespace SeasonService.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // ── Persistence ───────────────────────────────────────────────────────
        services.AddDbContext<SeasonDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("DefaultConnection")));

        services.AddScoped<ISeasonDbContext>(sp => sp.GetRequiredService<SeasonDbContext>());
        services.AddScoped<ISeasonDbQueryContext>(sp => sp.GetRequiredService<SeasonDbContext>());

        // ── Mapping ───────────────────────────────────────────────────────────
        services.AddSingleton<IMapper<DomainSeason, SeasonPersistenceModel>, SeasonMapper>();
        services.AddSingleton<IRehydrator<SeasonPersistenceModel, DomainSeason>, SeasonRehydrator>();

        services.AddSingleton<IMapper<DomainGame, ScheduledGamePersistenceModel>, ScheduledGameMapper>();
        services.AddSingleton<IRehydrator<ScheduledGamePersistenceModel, DomainGame>, ScheduledGameRehydrator>();

        // ── Outbox ────────────────────────────────────────────────────────────
        services.AddSingleton<IOutboxEventMapper, SeasonOutboxEventMapper>();
        services.AddScoped<IOutboxWriter, OutboxWriter>();

        // ── Outbox publisher pipeline ─────────────────────────────────────────
        var kafkaOptions = configuration.GetSection("Kafka").Get<KafkaOptions>()
            ?? throw new InvalidOperationException("Missing 'Kafka' configuration section.");
        services.AddKafkaProducer(kafkaOptions);

        services.Configure<OutboxPollingOptions>(configuration.GetSection("OutboxPolling"));
        services.AddSingleton<IOutboxRouteRegistry, SeasonOutboxRouteRegistry>();
        services.AddScoped<IOutboxPoller, OutboxPoller>();
        services.AddScoped<IOutboxMessageDispatcher, OutboxMessageDispatcher>();
        services.AddHostedService<OutboxPollingPublisher>();

        // ── Repositories ──────────────────────────────────────────────────────
        services.AddScoped<SeasonRepository>();
        services.AddScoped<IRepository<DomainSeason, SeasonId>>(
            sp => sp.GetRequiredService<SeasonRepository>());
        services.AddScoped<IPersistenceSynchronizer>(
            sp => sp.GetRequiredService<SeasonRepository>());

        services.AddScoped<ScheduledGameRepository>();
        services.AddScoped<IRepository<DomainGame, ScheduledGameId>>(
            sp => sp.GetRequiredService<ScheduledGameRepository>());
        services.AddScoped<IPersistenceSynchronizer>(
            sp => sp.GetRequiredService<ScheduledGameRepository>());

        // ── Unit of Work ──────────────────────────────────────────────────────
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        // ── External gRPC clients ─────────────────────────────────────────────
        services.AddGrpcClient<LeagueQueryService.LeagueQueryServiceClient>(o =>
            o.Address = new Uri(configuration["ServiceEndpoints:League"]!));

        services.AddGrpcClient<TeamQueryService.TeamQueryServiceClient>(o =>
            o.Address = new Uri(configuration["ServiceEndpoints:Team"]!));

        services.AddGrpcClient<StadiumQueryService.StadiumQueryServiceClient>(o =>
            o.Address = new Uri(configuration["ServiceEndpoints:Stadium"]!));

        // ── Query handlers ────────────────────────────────────────────────────
        // gRPC-backed
        services.AddScoped<IQueryHandler<LeagueExistsQuery, bool>, LeagueExistsQueryHandler>();
        services.AddScoped<IQueryHandler<GetDivisionQuery, DivisionDetail>, GetDivisionQueryHandler>();
        services.AddScoped<IQueryHandler<TeamExistsQuery, bool>, TeamExistsQueryHandler>();
        services.AddScoped<IQueryHandler<WasStadiumActiveOnQuery, bool>, WasStadiumActiveOnQueryHandler>();

        // DB-backed
        services.AddScoped<IQueryHandler<SeasonExistsQuery, bool>, SeasonExistsQueryHandler>();
        services.AddScoped<IQueryHandler<DoesSeasonContainTeamQuery, bool>, DoesSeasonContainTeamQueryHandler>();
        services.AddScoped<IQueryHandler<AnyGamesForTeamInSeasonQuery, bool>, AnyGamesForTeamInSeasonQueryHandler>();

        return services;
    }
}
