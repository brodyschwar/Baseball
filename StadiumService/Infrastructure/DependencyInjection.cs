using Baseball.Messaging.Configuration;
using Baseball.Messaging.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StadiumService.Application.Abstractions.Messaging;
using StadiumService.Application.Abstractions.Repositories;
using StadiumService.Application.Mappers;
using StadiumService.Application.Queries.Stadium.FindStadiumByExternalId;
using StadiumService.Application.Queries.Stadium.GetStadiumAttributePeriods;
using StadiumService.Application.Queries.Stadium.GetStadiumAttributesOn;
using StadiumService.Application.Queries.Stadium.WasStadiumActiveOn;
using StadiumService.Domain.ValueObjects;
using StadiumService.Infrastructure.Abstractions;
using StadiumService.Infrastructure.Abstractions.Mapping;
using StadiumService.Infrastructure.Abstractions.Outbox;
using StadiumService.Infrastructure.BackgroundServices;
using StadiumService.Infrastructure.Outbox;
using StadiumService.Infrastructure.Persistence;
using StadiumService.Infrastructure.Persistence.Mappers;
using StadiumService.Infrastructure.Persistence.PersistenceModels;
using StadiumService.Infrastructure.Queries.Stadium.FindStadiumByExternalId;
using StadiumService.Infrastructure.Queries.Stadium.GetStadiumAttributePeriods;
using StadiumService.Infrastructure.Queries.Stadium.GetStadiumAttributesOn;
using StadiumService.Infrastructure.Queries.Stadium.WasStadiumActiveOn;
using StadiumService.Infrastructure.Repositories;
using DomainStadium = StadiumService.Domain.Stadium.Stadium;

namespace StadiumService.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // ── Persistence ───────────────────────────────────────────────────────
        services.AddDbContext<StadiumDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("DefaultConnection")));

        services.AddScoped<IStadiumDbContext>(sp => sp.GetRequiredService<StadiumDbContext>());
        services.AddScoped<IStadiumDbQueryContext>(sp => sp.GetRequiredService<StadiumDbContext>());

        // ── Mapping ───────────────────────────────────────────────────────────
        services.AddSingleton<IMapper<DomainStadium, StadiumPersistenceModel>, StadiumMapper>();
        services.AddSingleton<IRehydrator<StadiumPersistenceModel, DomainStadium>, StadiumRehydrator>();

        // ── Outbox ────────────────────────────────────────────────────────────
        services.AddSingleton<IOutboxEventMapper, StadiumOutboxEventMapper>();
        services.AddScoped<IOutboxWriter, OutboxWriter>();

        // ── Outbox publisher pipeline ─────────────────────────────────────────
        var kafkaOptions = configuration.GetSection("Kafka").Get<KafkaOptions>()
            ?? throw new InvalidOperationException("Missing 'Kafka' configuration section.");
        services.AddKafkaProducer(kafkaOptions);

        services.Configure<OutboxPollingOptions>(configuration.GetSection("OutboxPolling"));
        services.AddSingleton<IOutboxRouteRegistry, StadiumOutboxRouteRegistry>();
        services.AddScoped<IOutboxPoller, OutboxPoller>();
        services.AddScoped<IOutboxMessageDispatcher, OutboxMessageDispatcher>();
        services.AddHostedService<OutboxPollingPublisher>();

        // ── Repositories ──────────────────────────────────────────────────────
        // Same instance is bound to both interfaces so the unit of work picks it
        // up as a synchronizer alongside the application's aggregate writes.
        services.AddScoped<StadiumRepository>();
        services.AddScoped<IRepository<DomainStadium, StadiumId>>(sp =>
            sp.GetRequiredService<StadiumRepository>());
        services.AddScoped<IPersistenceSynchronizer>(sp =>
            sp.GetRequiredService<StadiumRepository>());

        // ── Unit of Work ──────────────────────────────────────────────────────
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        // ── Internal query handlers ───────────────────────────────────────────
        services.AddScoped<
            IQueryHandler<FindStadiumByExternalIdQuery, FindStadiumByExternalIdResult>,
            FindStadiumByExternalIdQueryHandler>();

        services.AddScoped<
            IQueryHandler<WasStadiumActiveOnQuery, bool>,
            WasStadiumActiveOnQueryHandler>();

        services.AddScoped<
            IQueryHandler<GetStadiumAttributesOnQuery, StadiumAttributesResult>,
            GetStadiumAttributesOnQueryHandler>();

        services.AddScoped<
            IQueryHandler<GetStadiumAttributePeriodsQuery, IReadOnlyList<StadiumAttributePeriodResult>>,
            GetStadiumAttributePeriodsQueryHandler>();

        return services;
    }
}
