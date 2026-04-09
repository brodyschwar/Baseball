using ErrorOr;
using LeagueService.Application.Abstractions.Messaging;
using LeagueService.Application.Abstractions.Repositories;
using LeagueService.Domain.League;
using LeagueService.Domain.ValueObjects;
using DomainLeague = LeagueService.Domain.League.League;

namespace LeagueService.Application.Commands.League.AssignLeagueExternalId;

public class AssignLeagueExternalIdCommandHandler(
    IRepository<DomainLeague, LeagueId> _repository,
    IUnitOfWork _unitOfWork,
    TimeProvider _timeProvider)
    : ICommandHandler<AssignLeagueExternalIdCommand>
{
    /// <summary>
    /// Cross-league (source, value) uniqueness is enforced by the DB unique index.
    /// The aggregate handles same-league idempotence and source-already-assigned conflicts.
    /// </summary>
    public async Task<ErrorOr<Success>> HandleAsync(
        AssignLeagueExternalIdCommand command, CancellationToken cancellationToken = default)
    {
        var loadResult = await _repository.GetByIdAsync(command.LeagueId, cancellationToken);
        if (loadResult.IsError) return loadResult.Errors;

        var assignResult = loadResult.Value.AssignExternalId(command.Source, command.Value, _timeProvider);
        if (assignResult.IsError) return assignResult.Errors;

        var commitResult = await _unitOfWork.CommitAsync(cancellationToken);
        if (commitResult.IsError)
        {
            if (commitResult.Errors.Any(e => e.Code == IUnitOfWork.UniqueViolationCode))
                return LeagueDomainErrors.ExternalIdConflict(command.Source, command.Value);

            return commitResult.Errors;
        }

        return Result.Success;
    }
}
