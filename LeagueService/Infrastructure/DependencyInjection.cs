using LeagueService.Application.Abstractions.Repositories;
using LeagueService.Infrastructure.Abstractions;
using LeagueService.Infrastructure.Abstractions.Mapping;
using LeagueService.Infrastructure.Abstractions.Outbox;
using LeagueService.Infrastructure.Outbox;
using LeagueService.Infrastructure.Persistence;
using LeagueService.Infrastructure.Persistence.Mappers;
using LeagueService.Infrastructure.Persistence.PersistenceModels;
using LeagueService.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using DomainLeague = LeagueService.Domain.League.League;

namespace LeagueService.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // ── Persistence ───────────────────────────────────────────────────────
        services.AddDbContext<LeagueDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("DefaultConnection")));

        services.AddScoped<ILeagueDbContext>(sp => sp.GetRequiredService<LeagueDbContext>());
        services.AddScoped<ILeagueDbQueryContext>(sp => sp.GetRequiredService<LeagueDbContext>());

        // ── Mapping ───────────────────────────────────────────────────────────
        services.AddSingleton<IMapper<DomainLeague, LeaguePersistenceModel>, LeagueMapper>();
        services.AddSingleton<IRehydrator<LeaguePersistenceModel, DomainLeague>, LeagueRehydrator>();

        // ── Outbox ────────────────────────────────────────────────────────────
        // IOutboxEventMapper is registered by the Application layer (Phase 5).
        services.AddScoped<IOutboxWriter, OutboxWriter>();

        // ── Repositories ──────────────────────────────────────────────────────
        // Same instance bound to both IRepository<> and IPersistenceSynchronizer
        // so the unit of work picks it up alongside the application's writes.
        services.AddScoped<LeagueRepository>();
        services.AddScoped<IRepository<DomainLeague, LeagueService.Domain.ValueObjects.LeagueId>>(
            sp => sp.GetRequiredService<LeagueRepository>());
        services.AddScoped<IPersistenceSynchronizer>(
            sp => sp.GetRequiredService<LeagueRepository>());

        // ── Unit of Work ──────────────────────────────────────────────────────
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        return services;
    }
}
