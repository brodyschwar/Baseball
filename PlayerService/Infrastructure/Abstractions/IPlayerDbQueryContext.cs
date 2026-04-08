using Microsoft.EntityFrameworkCore;
using PlayerService.Infrastructure.Persistence.PersistenceModels;

namespace PlayerService.Infrastructure.Abstractions;

/// <summary>
/// Read-only persistence context. Every <see cref="DbSet{TEntity}"/> exposed here is
/// implicitly <c>AsNoTracking()</c> — query handlers in the Presentation layer use it
/// to fetch persistence models for projection without polluting the change tracker.
/// </summary>
public interface IPlayerDbQueryContext
{
    IQueryable<PlayerPersistenceModel>             Players             { get; }
    IQueryable<PlayerAliasPersistenceModel>        PlayerAliases       { get; }
    IQueryable<PlayerStatusPeriodPersistenceModel> PlayerStatusPeriods { get; }
    IQueryable<PlayerExternalIdPersistenceModel>   PlayerExternalIds   { get; }
}
