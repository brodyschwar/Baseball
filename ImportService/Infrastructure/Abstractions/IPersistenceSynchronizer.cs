using ErrorOr;

namespace ImportService.Infrastructure.Abstractions;

public interface IPersistenceSynchronizer
{
    ErrorOr<Success> Synchronize();
}
