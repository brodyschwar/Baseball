using ErrorOr;

namespace ImportService.Infrastructure.Abstractions.Mapping;

public interface IMapper<in TAggregate, in TPersistenceModel>
{
    ErrorOr<Success> Map(TAggregate aggregate, TPersistenceModel model);
}
