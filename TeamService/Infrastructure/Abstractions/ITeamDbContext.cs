using Microsoft.EntityFrameworkCore;
using TeamService.Infrastructure.Persistence.PersistenceModels;

namespace TeamService.Infrastructure.Abstractions;

/// <summary>
/// Tracking-mode persistence context. Used by the synchronized repository on the
/// write path: aggregates are loaded with EF tracking + Includes so the change
/// tracker can diff child collections at SaveChanges time.
/// </summary>
public interface ITeamDbContext
{
    DbSet<TeamPersistenceModel>               Teams           { get; }
    DbSet<TeamIdentityPeriodPersistenceModel> IdentityPeriods { get; }
    DbSet<TeamAliasPersistenceModel>          TeamAliases     { get; }
    DbSet<TeamExternalIdPersistenceModel>     TeamExternalIds { get; }
    DbSet<OutboxMessagePersistenceModel>      OutboxMessages  { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
