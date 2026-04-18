using StadiumService.Infrastructure.Persistence.PersistenceModels;

namespace StadiumService.Infrastructure.Abstractions;

/// <summary>
/// Read-only (AsNoTracking) query context. Query handlers depend on this exclusively
/// so they cannot accidentally pollute the EF Core change tracker.
/// </summary>
public interface IStadiumDbQueryContext
{
    IQueryable<StadiumPersistenceModel>                 Stadiums         { get; }
    IQueryable<StadiumExternalIdPersistenceModel>       StadiumExternalIds { get; }
    IQueryable<StadiumAttributesPeriodPersistenceModel> AttributePeriods { get; }
}
