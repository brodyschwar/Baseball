using ErrorOr;

namespace PlayerService.Application.Abstractions.Repositories;

public interface IUnitOfWork
{
    /// <summary>
    /// Error code surfaced by <see cref="CommitAsync"/> when the database rejects a
    /// write due to a unique-index violation (Postgres SQLSTATE 23505). Handlers that
    /// need to distinguish this conflict from other failures should match against this
    /// constant rather than hard-coding the string.
    /// </summary>
    public const string UniqueViolationCode = "Persistence.UniqueViolation";

    Task<ErrorOr<Success>> CommitAsync(CancellationToken cancellationToken = default);
}
