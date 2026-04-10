using ErrorOr;

namespace ImportService.Infrastructure.Abstractions.Mapping;

public interface IRehydrator<in TPersistenceModel, TAggregate>
{
    ErrorOr<TAggregate> Rehydrate(TPersistenceModel model);
}
