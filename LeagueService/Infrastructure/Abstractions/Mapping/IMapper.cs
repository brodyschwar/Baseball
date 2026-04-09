using ErrorOr;

namespace LeagueService.Infrastructure.Abstractions.Mapping;

/// <summary>
/// Maps a domain aggregate onto a (mutable) persistence model. Implementations must
/// reconcile child collections in place so that EF Core's change tracker can detect
/// inserted, updated, and removed children when the model was loaded with .Include().
/// </summary>
public interface IMapper<in TAggregateRoot, in TPersistenceModel>
{
    ErrorOr<Success> Map(TAggregateRoot aggregateRoot, TPersistenceModel persistenceModel);
}
