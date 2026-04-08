using ErrorOr;

namespace PlayerService.Application.Abstractions.Repositories;

public interface IUnitOfWork
{
    Task<ErrorOr<Success>> CommitAsync(CancellationToken cancellationToken = default);
}
