using ErrorOr;

namespace StadiumService.Infrastructure.Abstractions.Mapping;

/// <summary>
/// Maps a domain aggregate to its persistence model (domain → persistence, on save).
/// Mutates the persistence model in place so EF Core's change tracker observes the diff.
/// </summary>
public interface IMapper<TAggregateRoot, TPersistenceModel>
{
    ErrorOr<Success> Map(TAggregateRoot aggregate, TPersistenceModel model);
}
