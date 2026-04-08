using ErrorOr;
using TeamService.Application.Abstractions.Messaging;
using TeamService.Application.Abstractions.Repositories;
using TeamService.Domain.ValueObjects;
using DomainTeam = TeamService.Domain.Team.Team;

namespace TeamService.Application.Commands.Team.RemoveTeamExternalId;

public class RemoveTeamExternalIdCommandHandler(
    IRepository<DomainTeam, TeamId> _repository,
    IUnitOfWork _unitOfWork,
    TimeProvider _timeProvider)
    : ICommandHandler<RemoveTeamExternalIdCommand>
{
    public async Task<ErrorOr<Success>> HandleAsync(
        RemoveTeamExternalIdCommand command, CancellationToken cancellationToken = default)
    {
        var loadResult = await _repository.GetByIdAsync(command.TeamId, cancellationToken);
        if (loadResult.IsError) return loadResult.Errors;

        var removeResult = loadResult.Value.RemoveExternalId(command.Source, _timeProvider);
        if (removeResult.IsError) return removeResult.Errors;

        var commitResult = await _unitOfWork.CommitAsync(cancellationToken);
        if (commitResult.IsError) return commitResult.Errors;

        return Result.Success;
    }
}
