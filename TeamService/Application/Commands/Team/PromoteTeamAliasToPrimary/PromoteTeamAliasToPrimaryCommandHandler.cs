using ErrorOr;
using TeamService.Application.Abstractions.Messaging;
using TeamService.Application.Abstractions.Repositories;
using TeamService.Domain.ValueObjects;
using DomainTeam = TeamService.Domain.Team.Team;

namespace TeamService.Application.Commands.Team.PromoteTeamAliasToPrimary;

public class PromoteTeamAliasToPrimaryCommandHandler(
    IRepository<DomainTeam, TeamId> _repository,
    IUnitOfWork _unitOfWork,
    TimeProvider _timeProvider)
    : ICommandHandler<PromoteTeamAliasToPrimaryCommand>
{
    public async Task<ErrorOr<Success>> HandleAsync(
        PromoteTeamAliasToPrimaryCommand command, CancellationToken cancellationToken = default)
    {
        var loadResult = await _repository.GetByIdAsync(command.TeamId, cancellationToken);
        if (loadResult.IsError) return loadResult.Errors;

        var promoteResult = loadResult.Value.PromoteAliasToPrimary(command.AliasId, _timeProvider);
        if (promoteResult.IsError) return promoteResult.Errors;

        var commitResult = await _unitOfWork.CommitAsync(cancellationToken);
        if (commitResult.IsError) return commitResult.Errors;

        return Result.Success;
    }
}
