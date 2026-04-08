using Baseball.Messaging.Configuration;
using Baseball.Messaging.Extensions;
using Microsoft.EntityFrameworkCore;
using PlayerService.Application.Abstractions.Messaging;
using PlayerService.Infrastructure.BackgroundServices;
using PlayerService.Infrastructure.Outbox;
using PlayerService.Application.Abstractions.Repositories;
using PlayerService.Application.Mappers;
using PlayerService.Application.Queries.Player.FindPlayerByExternalId;
using PlayerService.Domain.ValueObjects;
using PlayerService.Infrastructure.Abstractions;
using PlayerService.Infrastructure.Abstractions.Mapping;
using PlayerService.Infrastructure.Abstractions.Outbox;
using PlayerService.Infrastructure.Persistence;
using PlayerService.Infrastructure.Persistence.Mappers;
using PlayerService.Infrastructure.Persistence.PersistenceModels;
using PlayerService.Infrastructure.Queries.Player.FindPlayerByExternalId;
using PlayerService.Infrastructure.Queries.Player.ResolvePlayerByName;
using PlayerService.Infrastructure.Repositories;
using DomainPlayer = PlayerService.Domain.Player.Player;

namespace PlayerService.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // ── Persistence ───────────────────────────────────────────────────────
        services.AddDbContext<PlayerDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("DefaultConnection")));

        services.AddScoped<IPlayerDbContext>(sp => sp.GetRequiredService<PlayerDbContext>());
        services.AddScoped<IPlayerDbQueryContext>(sp => sp.GetRequiredService<PlayerDbContext>());

        // ── Mapping ───────────────────────────────────────────────────────────
        services.AddSingleton<IMapper<DomainPlayer, PlayerPersistenceModel>, PlayerMapper>();
        services.AddSingleton<IRehydrator<PlayerPersistenceModel, DomainPlayer>, PlayerRehydrator>();

        // ── Outbox ────────────────────────────────────────────────────────────
        services.AddSingleton<IOutboxEventMapper, PlayerOutboxEventMapper>();
        services.AddScoped<IOutboxWriter, OutboxWriter>();

        // ── Outbox publisher pipeline ─────────────────────────────────────────
        var kafkaOptions = configuration.GetSection("Kafka").Get<KafkaOptions>()
            ?? throw new InvalidOperationException("Missing 'Kafka' configuration section.");
        services.AddKafkaProducer(kafkaOptions);

        services.Configure<OutboxPollingOptions>(configuration.GetSection("OutboxPolling"));
        services.AddSingleton<IOutboxRouteRegistry, PlayerOutboxRouteRegistry>();
        services.AddScoped<IOutboxPoller, OutboxPoller>();
        services.AddScoped<IOutboxMessageDispatcher, OutboxMessageDispatcher>();
        services.AddHostedService<OutboxPollingPublisher>();

        // ── Repositories ──────────────────────────────────────────────────────
        // Same instance is bound to both IRepository<> and IPersistenceSynchronizer
        // so the unit of work picks it up alongside the application's writes.
        services.AddScoped<PlayerRepository>();
        services.AddScoped<IRepository<DomainPlayer, PlayerId>>(sp => sp.GetRequiredService<PlayerRepository>());
        services.AddScoped<IPersistenceSynchronizer>(sp => sp.GetRequiredService<PlayerRepository>());

        // ── Unit of Work ──────────────────────────────────────────────────────
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        // ── Internal queries ──────────────────────────────────────────────────
        services.AddScoped<
            IQueryHandler<FindPlayerByExternalIdQuery, FindPlayerByExternalIdResult>,
            FindPlayerByExternalIdQueryHandler>();

        // Trigram alias search — raw SQL, lives behind an interface so the
        // ResolvePlayerByName handler in Presentation stays testable.
        services.AddScoped<IPlayerAliasFuzzyQuery, PlayerAliasFuzzyQuery>();

        return services;
    }
}
