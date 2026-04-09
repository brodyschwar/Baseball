using ErrorOr;
using StadiumService.Domain;

namespace StadiumService.Application.Abstractions.Repositories;

/// <summary>
/// Aggregate-shaped persistence port. Concrete implementations live in Infrastructure
/// and back the abstraction with EF Core via the synchronized repository pattern.
/// </summary>
public interface IRepository<TAggregateRoot, in TId>
    where TAggregateRoot : AggregateRoot<TId>
    where TId : notnull
{
    Task<ErrorOr<TAggregateRoot>> GetByIdAsync(TId id, CancellationToken cancellationToken = default);
    Task<ErrorOr<Success>> AddAsync(TAggregateRoot aggregateRoot, CancellationToken cancellationToken = default);
    ErrorOr<Success> Remove(TAggregateRoot aggregateRoot);
}
