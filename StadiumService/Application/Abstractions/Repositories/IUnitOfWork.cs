using ErrorOr;

namespace StadiumService.Application.Abstractions.Repositories;

public interface IUnitOfWork
{
    /// <summary>
    /// Error code surfaced by <see cref="CommitAsync"/> when the database rejects a
    /// write due to a unique-index violation (Postgres SQLSTATE 23505).
    /// </summary>
    public const string UniqueViolationCode = "Persistence.UniqueViolation";

    Task<ErrorOr<Success>> CommitAsync(CancellationToken cancellationToken = default);
}
