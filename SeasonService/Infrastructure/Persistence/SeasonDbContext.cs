using Microsoft.EntityFrameworkCore;
using SeasonService.Infrastructure.Abstractions;
using SeasonService.Infrastructure.Persistence.PersistenceModels;

namespace SeasonService.Infrastructure.Persistence;

public class SeasonDbContext(DbContextOptions<SeasonDbContext> options)
    : DbContext(options), ISeasonDbContext, ISeasonDbQueryContext
{
    public DbSet<SeasonPersistenceModel>        Seasons        { get; set; } = null!;
    public DbSet<TeamSeasonPersistenceModel>    TeamSeasons    { get; set; } = null!;
    public DbSet<ScheduledGamePersistenceModel> ScheduledGames { get; set; } = null!;
    public DbSet<OutboxMessagePersistenceModel> OutboxMessages { get; set; } = null!;

    // ── ISeasonDbQueryContext ─────────────────────────────────────────────────
    // Read-only context surfaces tables as untracked queryables so query handlers
    // cannot accidentally pollute the change tracker.
    IQueryable<SeasonPersistenceModel>        ISeasonDbQueryContext.Seasons        => Seasons.AsNoTracking();
    IQueryable<TeamSeasonPersistenceModel>    ISeasonDbQueryContext.TeamSeasons    => TeamSeasons.AsNoTracking();
    IQueryable<ScheduledGamePersistenceModel> ISeasonDbQueryContext.ScheduledGames => ScheduledGames.AsNoTracking();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(SeasonDbContext).Assembly);
    }
}
