using Microsoft.EntityFrameworkCore;
using SeasonService.Infrastructure.Persistence.PersistenceModels;

namespace SeasonService.Infrastructure.Abstractions;

/// <summary>
/// Tracking-mode persistence context. Used by the synchronized repositories on the
/// write path: aggregates are loaded with EF tracking + Includes so the change
/// tracker can diff child collections at SaveChanges time.
/// </summary>
public interface ISeasonDbContext
{
    DbSet<SeasonPersistenceModel>        Seasons        { get; }
    DbSet<TeamSeasonPersistenceModel>    TeamSeasons    { get; }
    DbSet<ScheduledGamePersistenceModel> ScheduledGames { get; }
    DbSet<OutboxMessagePersistenceModel> OutboxMessages { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
