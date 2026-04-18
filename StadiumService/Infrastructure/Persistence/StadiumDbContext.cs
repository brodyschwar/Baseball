using Microsoft.EntityFrameworkCore;
using StadiumService.Infrastructure.Abstractions;
using StadiumService.Infrastructure.Persistence.PersistenceModels;

namespace StadiumService.Infrastructure.Persistence;

public class StadiumDbContext(DbContextOptions<StadiumDbContext> options)
    : DbContext(options), IStadiumDbContext, IStadiumDbQueryContext
{
    public DbSet<StadiumPersistenceModel>                  Stadiums         { get; set; } = null!;
    public DbSet<StadiumExternalIdPersistenceModel>         StadiumExternalIds { get; set; } = null!;
    public DbSet<StadiumAttributesPeriodPersistenceModel>   AttributePeriods { get; set; } = null!;
    public DbSet<OutboxMessagePersistenceModel>             OutboxMessages   { get; set; } = null!;

    // ── IStadiumDbQueryContext ────────────────────────────────────────────────
    // Read-only surfaces of the same tables as untracked queryables so query
    // handlers cannot accidentally pollute the change tracker.
    IQueryable<StadiumPersistenceModel>                 IStadiumDbQueryContext.Stadiums          => Stadiums.AsNoTracking();
    IQueryable<StadiumExternalIdPersistenceModel>       IStadiumDbQueryContext.StadiumExternalIds => StadiumExternalIds.AsNoTracking();
    IQueryable<StadiumAttributesPeriodPersistenceModel> IStadiumDbQueryContext.AttributePeriods   => AttributePeriods.AsNoTracking();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // No pg_trgm extension — StadiumService has no fuzzy name resolution.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(StadiumDbContext).Assembly);
    }
}
