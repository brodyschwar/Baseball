using ErrorOr;
using PlayerService.Application.Abstractions.Repositories;
using PlayerService.Infrastructure.Abstractions;

namespace PlayerService.Infrastructure.Repositories;

public class UnitOfWork(
    IEnumerable<IPersistenceSynchronizer> _synchronizers,
    IPlayerDbContext _context)
    : IUnitOfWork
{
    public async Task<ErrorOr<Success>> CommitAsync(CancellationToken cancellationToken = default)
    {
        var sync = Synchronize();
        if (sync.IsError) return sync.Errors;

        return await SaveChangesAsync(cancellationToken);
    }

    private ErrorOr<Success> Synchronize()
    {
        foreach (var synchronizer in _synchronizers)
        {
            var result = synchronizer.Synchronize();
            if (result.IsError) return result.Errors;
        }

        return Result.Success;
    }

    private async Task<ErrorOr<Success>> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            return Error.Failure("UnitOfWork.SaveChangesAsync", ex.Message);
        }

        return Result.Success;
    }
}
