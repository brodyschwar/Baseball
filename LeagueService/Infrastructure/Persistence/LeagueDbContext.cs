using LeagueService.Infrastructure.Abstractions;
using LeagueService.Infrastructure.Persistence.PersistenceModels;
using Microsoft.EntityFrameworkCore;

namespace LeagueService.Infrastructure.Persistence;

public class LeagueDbContext(DbContextOptions<LeagueDbContext> options)
    : DbContext(options), ILeagueDbContext, ILeagueDbQueryContext
{
    public DbSet<LeaguePersistenceModel>           Leagues           { get; set; } = null!;
    public DbSet<LeagueStructurePersistenceModel>  LeagueStructures  { get; set; } = null!;
    public DbSet<ConferencePersistenceModel>       Conferences       { get; set; } = null!;
    public DbSet<DivisionPersistenceModel>         Divisions         { get; set; } = null!;
    public DbSet<LeagueExternalIdPersistenceModel> LeagueExternalIds { get; set; } = null!;
    public DbSet<OutboxMessagePersistenceModel>    OutboxMessages    { get; set; } = null!;

    // ── ILeagueDbQueryContext ──────────────────────────────────────────────────
    IQueryable<LeaguePersistenceModel>           ILeagueDbQueryContext.Leagues           => Leagues.AsNoTracking();
    IQueryable<LeagueStructurePersistenceModel>  ILeagueDbQueryContext.LeagueStructures  => LeagueStructures.AsNoTracking();
    IQueryable<ConferencePersistenceModel>       ILeagueDbQueryContext.Conferences       => Conferences.AsNoTracking();
    IQueryable<DivisionPersistenceModel>         ILeagueDbQueryContext.Divisions         => Divisions.AsNoTracking();
    IQueryable<LeagueExternalIdPersistenceModel> ILeagueDbQueryContext.LeagueExternalIds => LeagueExternalIds.AsNoTracking();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(LeagueDbContext).Assembly);
    }
}
