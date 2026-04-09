using ErrorOr;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using SeasonService.Application.Abstractions.Repositories;
using SeasonService.Infrastructure.Abstractions;

namespace SeasonService.Infrastructure.Repositories;

public class UnitOfWork(
    IEnumerable<IPersistenceSynchronizer> _synchronizers,
    ISeasonDbContext _context)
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
