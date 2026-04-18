using Microsoft.EntityFrameworkCore;
using StadiumService.Infrastructure.Persistence.PersistenceModels;

namespace StadiumService.Infrastructure.Abstractions;

/// <summary>
/// Tracked write context. Used by repositories and the outbox writer.
/// Query handlers depend on <see cref="IStadiumDbQueryContext"/> instead.
/// </summary>
public interface IStadiumDbContext
{
    DbSet<StadiumPersistenceModel>                  Stadiums         { get; }
    DbSet<StadiumExternalIdPersistenceModel>         StadiumExternalIds { get; }
    DbSet<StadiumAttributesPeriodPersistenceModel>   AttributePeriods { get; }
    DbSet<OutboxMessagePersistenceModel>             OutboxMessages   { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
