using TeamService.Infrastructure.Persistence.PersistenceModels;

namespace TeamService.Infrastructure.Abstractions;

/// <summary>
/// Read-only persistence context. Every <see cref="IQueryable{T}"/> exposed here is
/// implicitly <c>AsNoTracking()</c> — query handlers use it to fetch persistence models
/// for projection without polluting the change tracker.
/// </summary>
public interface ITeamDbQueryContext
{
    IQueryable<TeamPersistenceModel>               Teams           { get; }
    IQueryable<TeamIdentityPeriodPersistenceModel> IdentityPeriods { get; }
    IQueryable<TeamAliasPersistenceModel>          TeamAliases     { get; }
    IQueryable<TeamExternalIdPersistenceModel>     TeamExternalIds { get; }
}
