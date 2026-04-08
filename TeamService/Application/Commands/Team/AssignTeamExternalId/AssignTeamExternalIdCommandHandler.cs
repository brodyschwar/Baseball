using ErrorOr;
using TeamService.Application.Abstractions.Messaging;
using TeamService.Application.Abstractions.Repositories;
using TeamService.Application.Team;
using TeamService.Domain.ValueObjects;
using DomainTeam = TeamService.Domain.Team.Team;

namespace TeamService.Application.Commands.Team.AssignTeamExternalId;

public class AssignTeamExternalIdCommandHandler(
    IRepository<DomainTeam, TeamId> _repository,
    IUnitOfWork _unitOfWork,
    TimeProvider _timeProvider)
    : ICommandHandler<AssignTeamExternalIdCommand>
{
    /// <summary>
    /// Cross-team <c>(source, value)</c> uniqueness is enforced by the
    /// <c>ux_team_external_ids_source_value</c> index. We rely on the database to reject
    /// duplicate assignments atomically rather than doing a non-transactional pre-check.
    /// The aggregate still enforces same-team invariants (idempotence, one value per source).
    /// </summary>
    public async Task<ErrorOr<Success>> HandleAsync(
        AssignTeamExternalIdCommand command, CancellationToken cancellationToken = default)
    {
        var loadResult = await _repository.GetByIdAsync(command.TeamId, cancellationToken);
        if (loadResult.IsError) return loadResult.Errors;

        var assignResult = loadResult.Value.AssignExternalId(command.ExternalId, _timeProvider);
        if (assignResult.IsError) return assignResult.Errors;

        var commitResult = await _unitOfWork.CommitAsync(cancellationToken);
        if (commitResult.IsError)
        {
            if (commitResult.Errors.Any(e => e.Code == IUnitOfWork.UniqueViolationCode))
                return TeamErrors.ExternalIdConflict([command.ExternalId]);

            return commitResult.Errors;
        }

        return Result.Success;
    }
}
