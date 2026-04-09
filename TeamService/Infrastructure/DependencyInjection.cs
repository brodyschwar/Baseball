using Baseball.Messaging.Configuration;
using Baseball.Messaging.Extensions;
using Microsoft.EntityFrameworkCore;
using TeamService.Application.Abstractions.Messaging;
using TeamService.Application.Abstractions.Repositories;
using TeamService.Application.Mappers;
using TeamService.Application.Queries.Team.FindTeamByExternalId;
using TeamService.Domain.ValueObjects;
using TeamService.Infrastructure.Abstractions;
using TeamService.Infrastructure.Abstractions.Mapping;
using TeamService.Application.Abstractions.Outbox;
using TeamService.Infrastructure.Abstractions.Outbox;
using TeamService.Infrastructure.BackgroundServices;
using TeamService.Infrastructure.Outbox;
using TeamService.Infrastructure.Persistence;
using TeamService.Infrastructure.Persistence.Mappers;
using TeamService.Infrastructure.Persistence.PersistenceModels;
using TeamService.Infrastructure.Queries.Team.FindTeamByExternalId;
using TeamService.Infrastructure.Queries.Team.ResolveTeamByName;
using TeamService.Infrastructure.Repositories;
using DomainTeam = TeamService.Domain.Team.Team;

namespace TeamService.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // ── Persistence ───────────────────────────────────────────────────────
        services.AddDbContext<TeamDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("DefaultConnection")));

        services.AddScoped<ITeamDbContext>(sp => sp.GetRequiredService<TeamDbContext>());
        services.AddScoped<ITeamDbQueryContext>(sp => sp.GetRequiredService<TeamDbContext>());

        // ── Mapping ───────────────────────────────────────────────────────────
        services.AddSingleton<IMapper<DomainTeam, TeamPersistenceModel>, TeamMapper>();
        services.AddSingleton<IRehydrator<TeamPersistenceModel, DomainTeam>, TeamRehydrator>();

        // ── Outbox ────────────────────────────────────────────────────────────
        services.AddSingleton<IOutboxEventMapper, TeamOutboxEventMapper>();
        services.AddScoped<IOutboxWriter, OutboxWriter>();

        // ── Outbox publisher pipeline ─────────────────────────────────────────
        var kafkaOptions = configuration.GetSection("Kafka").Get<KafkaOptions>()
            ?? throw new InvalidOperationException("Missing 'Kafka' configuration section.");
        services.AddKafkaProducer(kafkaOptions);

        services.Configure<OutboxPollingOptions>(configuration.GetSection("OutboxPolling"));
        services.AddSingleton<IOutboxRouteRegistry, TeamOutboxRouteRegistry>();
        services.AddScoped<IOutboxPoller, OutboxPoller>();
        services.AddScoped<IOutboxMessageDispatcher, OutboxMessageDispatcher>();
        services.AddHostedService<OutboxPollingPublisher>();

        // ── Repositories ──────────────────────────────────────────────────────
        // Same instance is bound to both IRepository<> and IPersistenceSynchronizer
        // so the unit of work picks it up alongside the application's writes.
        services.AddScoped<TeamRepository>();
        services.AddScoped<IRepository<DomainTeam, TeamId>>(sp => sp.GetRequiredService<TeamRepository>());
        services.AddScoped<IPersistenceSynchronizer>(sp => sp.GetRequiredService<TeamRepository>());

        // ── Unit of Work ──────────────────────────────────────────────────────
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        // ── Internal queries ──────────────────────────────────────────────────
        services.AddScoped<
            IQueryHandler<FindTeamByExternalIdQuery, FindTeamByExternalIdResult>,
            FindTeamByExternalIdQueryHandler>();

        // Trigram alias search — raw SQL, lives behind an interface so the
        // ResolveTeamByName handler stays testable.
        services.AddScoped<ITeamAliasFuzzyQuery, TeamAliasFuzzyQuery>();

        return services;
    }
}
