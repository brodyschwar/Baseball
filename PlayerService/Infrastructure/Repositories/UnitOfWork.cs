using ErrorOr;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using PlayerService.Application.Abstractions.Repositories;
using PlayerService.Infrastructure.Abstractions;

namespace PlayerService.Infrastructure.Repositories;

public class UnitOfWork(
    IEnumerable<IPersistenceSynchronizer> _synchronizers,
    IPlayerDbContext _context)
    : IUnitOfWork
{
    private const string PostgresUniqueViolation = "23505";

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
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException pg
                                           && pg.SqlState == PostgresUniqueViolation)
        {
            // Translated to a typed conflict so handlers can react to it via ErrorOr instead
            // of unwinding through a generic infrastructure failure. The constraint name lets
            // handlers tell which uniqueness rule was violated.
            return Error.Conflict(
                IUnitOfWork.UniqueViolationCode,
                pg.ConstraintName ?? pg.MessageText);
        }
        catch (Exception ex)
        {
            return Error.Failure("UnitOfWork.SaveChangesAsync", ex.Message);
        }

        return Result.Success;
    }
}
