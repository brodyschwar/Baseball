using ErrorOr;
using ImportService.Domain;

namespace ImportService.Application.Abstractions.Repositories;

public interface IRepository<TAggregateRoot, in TId>
    where TAggregateRoot : AggregateRoot<TId>
    where TId : notnull
{
    Task<ErrorOr<TAggregateRoot>> GetByIdAsync(TId id, CancellationToken cancellationToken = default);
    Task<ErrorOr<Success>> AddAsync(TAggregateRoot aggregateRoot, CancellationToken cancellationToken = default);
    ErrorOr<Success> Update(TAggregateRoot aggregateRoot);
}
