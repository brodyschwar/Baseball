using Microsoft.EntityFrameworkCore;
using PlayerService.Infrastructure.Persistence.PersistenceModels;

namespace PlayerService.Infrastructure.Abstractions;

/// <summary>
/// Tracking-mode persistence context. Used by the synchronized repository on the
/// write path: aggregates are loaded with EF tracking + Includes so the change
/// tracker can diff child collections at SaveChanges time.
/// </summary>
public interface IPlayerDbContext
{
    DbSet<PlayerPersistenceModel>             Players           { get; }
    DbSet<PlayerAliasPersistenceModel>        PlayerAliases     { get; }
    DbSet<PlayerStatusPeriodPersistenceModel> PlayerStatusPeriods { get; }
    DbSet<PlayerExternalIdPersistenceModel>   PlayerExternalIds { get; }
    DbSet<OutboxMessagePersistenceModel>      OutboxMessages    { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
