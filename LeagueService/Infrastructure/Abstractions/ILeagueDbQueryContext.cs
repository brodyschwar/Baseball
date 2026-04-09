using LeagueService.Infrastructure.Persistence.PersistenceModels;

namespace LeagueService.Infrastructure.Abstractions;

/// <summary>
/// Read-only persistence context. Every queryable exposed here is implicitly
/// <c>AsNoTracking()</c> — query handlers use it to fetch persistence models for
/// projection without polluting the change tracker.
/// </summary>
public interface ILeagueDbQueryContext
{
    IQueryable<LeaguePersistenceModel>           Leagues           { get; }
    IQueryable<LeagueStructurePersistenceModel>  LeagueStructures  { get; }
    IQueryable<ConferencePersistenceModel>       Conferences       { get; }
    IQueryable<DivisionPersistenceModel>         Divisions         { get; }
    IQueryable<LeagueExternalIdPersistenceModel> LeagueExternalIds { get; }
}
