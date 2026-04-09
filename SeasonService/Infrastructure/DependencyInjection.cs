using Microsoft.EntityFrameworkCore;
using SeasonService.Application.Abstractions.Repositories;
using SeasonService.Domain.ScheduledGame;
using SeasonService.Domain.ValueObjects;
using SeasonService.Infrastructure.Abstractions;
using SeasonService.Infrastructure.Abstractions.Mapping;
using SeasonService.Infrastructure.Abstractions.Outbox;
using SeasonService.Infrastructure.Persistence;
using SeasonService.Infrastructure.Persistence.Mappers;
using SeasonService.Infrastructure.Persistence.PersistenceModels;
using SeasonService.Infrastructure.Repositories;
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
        // IOutboxEventMapper is registered in Phase 5 (Application/Mappers/SeasonOutboxEventMapper)
        // along with outbox routes and the polling publisher.
        services.AddScoped<IOutboxWriter, OutboxWriter>();

        // ── Repositories ──────────────────────────────────────────────────────
        // Each repository is bound to its specific interface, the generic IRepository<>,
        // AND IPersistenceSynchronizer so the unit of work picks it up.
        services.AddScoped<SeasonRepository>();
        services.AddScoped<ISeasonRepository>(sp => sp.GetRequiredService<SeasonRepository>());
        services.AddScoped<IRepository<DomainSeason, SeasonId>>(
            sp => sp.GetRequiredService<SeasonRepository>());
        services.AddScoped<IPersistenceSynchronizer>(
            sp => sp.GetRequiredService<SeasonRepository>());

        services.AddScoped<ScheduledGameRepository>();
        services.AddScoped<IScheduledGameRepository>(sp => sp.GetRequiredService<ScheduledGameRepository>());
        services.AddScoped<IRepository<DomainGame, ScheduledGameId>>(
            sp => sp.GetRequiredService<ScheduledGameRepository>());
        services.AddScoped<IPersistenceSynchronizer>(
            sp => sp.GetRequiredService<ScheduledGameRepository>());

        // ── Unit of Work ──────────────────────────────────────────────────────
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        return services;
    }
}
