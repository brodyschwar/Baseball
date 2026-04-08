using Microsoft.EntityFrameworkCore;
using TeamService.Infrastructure.Abstractions;
using TeamService.Infrastructure.Persistence.PersistenceModels;

namespace TeamService.Infrastructure.Persistence;

public class TeamDbContext(DbContextOptions<TeamDbContext> options)
    : DbContext(options), ITeamDbContext, ITeamDbQueryContext
{
    public DbSet<TeamPersistenceModel>               Teams           { get; set; } = null!;
    public DbSet<TeamIdentityPeriodPersistenceModel> IdentityPeriods { get; set; } = null!;
    public DbSet<TeamAliasPersistenceModel>          TeamAliases     { get; set; } = null!;
    public DbSet<TeamExternalIdPersistenceModel>     TeamExternalIds { get; set; } = null!;
    public DbSet<OutboxMessagePersistenceModel>      OutboxMessages  { get; set; } = null!;

    // ── ITeamDbQueryContext ───────────────────────────────────────────────────
    // Read-only context surfaces the same tables as untracked queryables so query
    // handlers cannot accidentally pollute the change tracker.
    IQueryable<TeamPersistenceModel>               ITeamDbQueryContext.Teams           => Teams.AsNoTracking();
    IQueryable<TeamIdentityPeriodPersistenceModel> ITeamDbQueryContext.IdentityPeriods => IdentityPeriods.AsNoTracking();
    IQueryable<TeamAliasPersistenceModel>          ITeamDbQueryContext.TeamAliases     => TeamAliases.AsNoTracking();
    IQueryable<TeamExternalIdPersistenceModel>     ITeamDbQueryContext.TeamExternalIds => TeamExternalIds.AsNoTracking();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasPostgresExtension("pg_trgm");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(TeamDbContext).Assembly);
    }
}
