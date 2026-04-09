using ErrorOr;

namespace SeasonService.Infrastructure.Abstractions.Mapping;

/// <summary>
/// Reconstructs a domain aggregate from its persisted form.
/// </summary>
public interface IRehydrator<in TPersistenceModel, TAggregateRoot>
{
    ErrorOr<TAggregateRoot> Rehydrate(TPersistenceModel persistenceModel);
}
