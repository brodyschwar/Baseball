using ErrorOr;
using TeamService.Application.Abstractions.Messaging;
using TeamService.Application.Abstractions.Repositories;
using TeamService.Domain.ValueObjects;
using DomainTeam = TeamService.Domain.Team.Team;

namespace TeamService.Application.Commands.Team.AddTeamAlias;

public class AddTeamAliasCommandHandler(
    IRepository<DomainTeam, TeamId> _repository,
    IUnitOfWork _unitOfWork,
    TimeProvider _timeProvider)
    : ICommandHandler<AddTeamAliasCommand, TeamAliasId>
{
    public async Task<ErrorOr<TeamAliasId>> HandleAsync(
        AddTeamAliasCommand command, CancellationToken cancellationToken = default)
    {
        var loadResult = await _repository.GetByIdAsync(command.TeamId, cancellationToken);
        if (loadResult.IsError) return loadResult.Errors;

        var addResult = loadResult.Value.AddAlias(command.Value, command.Source, _timeProvider);
        if (addResult.IsError) return addResult.Errors;

        var commitResult = await _unitOfWork.CommitAsync(cancellationToken);
        if (commitResult.IsError) return commitResult.Errors;

        return addResult.Value;
    }
}
