using ErrorOr;

namespace StadiumService.Infrastructure.Abstractions.Mapping;

/// <summary>
/// Reconstructs a domain aggregate from its persistence representation.
/// Does not raise domain events.
/// </summary>
public interface IRehydrator<TPersistenceModel, TAggregateRoot>
{
    ErrorOr<TAggregateRoot> Rehydrate(TPersistenceModel model);
}
