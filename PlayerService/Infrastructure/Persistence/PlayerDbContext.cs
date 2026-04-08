using Microsoft.EntityFrameworkCore;
using PlayerService.Infrastructure.Abstractions;
using PlayerService.Infrastructure.Persistence.PersistenceModels;

namespace PlayerService.Infrastructure.Persistence;

public class PlayerDbContext(DbContextOptions<PlayerDbContext> options)
    : DbContext(options), IPlayerDbContext, IPlayerDbQueryContext
{
    public DbSet<PlayerPersistenceModel>             Players             { get; set; } = null!;
    public DbSet<PlayerAliasPersistenceModel>        PlayerAliases       { get; set; } = null!;
    public DbSet<PlayerStatusPeriodPersistenceModel> PlayerStatusPeriods { get; set; } = null!;
    public DbSet<PlayerExternalIdPersistenceModel>   PlayerExternalIds   { get; set; } = null!;
    public DbSet<OutboxMessagePersistenceModel>      OutboxMessages      { get; set; } = null!;

    // ── IPlayerDbQueryContext ─────────────────────────────────────────────────
    // Read-only context surfaces the same tables as untracked queryables so query
    // handlers cannot accidentally pollute the change tracker.
    IQueryable<PlayerPersistenceModel>             IPlayerDbQueryContext.Players             => Players.AsNoTracking();
    IQueryable<PlayerAliasPersistenceModel>        IPlayerDbQueryContext.PlayerAliases       => PlayerAliases.AsNoTracking();
    IQueryable<PlayerStatusPeriodPersistenceModel> IPlayerDbQueryContext.PlayerStatusPeriods => PlayerStatusPeriods.AsNoTracking();
    IQueryable<PlayerExternalIdPersistenceModel>   IPlayerDbQueryContext.PlayerExternalIds   => PlayerExternalIds.AsNoTracking();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasPostgresExtension("pg_trgm");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(PlayerDbContext).Assembly);
    }
}
