using SeasonService.Infrastructure.Persistence.PersistenceModels;

namespace SeasonService.Infrastructure.Abstractions;

/// <summary>
/// Read-only persistence context. Every <see cref="IQueryable{T}"/> exposed here is
/// implicitly <c>AsNoTracking()</c> — query handlers use it to project data without
/// polluting the change tracker.
/// </summary>
public interface ISeasonDbQueryContext
{
    IQueryable<SeasonPersistenceModel>        Seasons        { get; }
    IQueryable<TeamSeasonPersistenceModel>    TeamSeasons    { get; }
    IQueryable<ScheduledGamePersistenceModel> ScheduledGames { get; }
}
