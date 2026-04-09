using LeagueService.Infrastructure.Persistence.PersistenceModels;
using Microsoft.EntityFrameworkCore;

namespace LeagueService.Infrastructure.Abstractions;

/// <summary>
/// Tracking-mode persistence context. Used by the synchronized repository on the
/// write path: aggregates are loaded with EF tracking + Includes so the change
/// tracker can diff child collections at SaveChanges time.
/// </summary>
public interface ILeagueDbContext
{
    DbSet<LeaguePersistenceModel>            Leagues          { get; }
    DbSet<LeagueStructurePersistenceModel>   LeagueStructures { get; }
    DbSet<ConferencePersistenceModel>        Conferences      { get; }
    DbSet<DivisionPersistenceModel>          Divisions        { get; }
    DbSet<LeagueExternalIdPersistenceModel>  LeagueExternalIds { get; }
    DbSet<OutboxMessagePersistenceModel>     OutboxMessages   { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
