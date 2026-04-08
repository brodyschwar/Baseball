using ErrorOr;
using PlayerService.Application.Abstractions.Messaging;
using PlayerService.Application.Abstractions.Repositories;
using PlayerService.Application.Player;
using PlayerService.Domain.ValueObjects;
using DomainPlayer = PlayerService.Domain.Player.Player;

namespace PlayerService.Application.Commands.Player.AssignPlayerExternalId;

public class AssignPlayerExternalIdCommandHandler(
    IRepository<DomainPlayer, PlayerId> _repository,
    IUnitOfWork _unitOfWork)
    : ICommandHandler<AssignPlayerExternalIdCommand>
{
    /// <summary>
    /// Cross-player <c>(source, value)</c> uniqueness is enforced by the
    /// <c>ux_player_external_ids_source_value</c> index. We rely on the database to atomically
    /// reject duplicate assignments instead of doing a non-transactional pre-check (which
    /// races under concurrent writes). The aggregate still enforces same-player invariants
    /// (idempotence on identical assignment, no two values per source).
    /// </summary>
    private const string UniqueViolationCode = "Persistence.UniqueViolation";

    public async Task<ErrorOr<Success>> HandleAsync(
        AssignPlayerExternalIdCommand command, CancellationToken cancellationToken = default)
    {
        var loadResult = await _repository.GetByIdAsync(command.PlayerId, cancellationToken);
        if (loadResult.IsError) return loadResult.Errors;

        var assignResult = loadResult.Value.AssignExternalId(command.ExternalId);
        if (assignResult.IsError) return assignResult.Errors;

        var commitResult = await _unitOfWork.CommitAsync(cancellationToken);
        if (commitResult.IsError)
        {
            if (commitResult.Errors.Any(e => e.Code == UniqueViolationCode))
                return PlayerErrors.ExternalIdConflict(new[] { command.ExternalId });

            return commitResult.Errors;
        }

        return Result.Success;
    }
}
