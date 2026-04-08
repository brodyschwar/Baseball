using ErrorOr;
using TeamService.Application.Abstractions.Messaging;
using TeamService.Application.Abstractions.Repositories;
using TeamService.Domain.ValueObjects;
using DomainTeam = TeamService.Domain.Team.Team;

namespace TeamService.Application.Commands.Team.ChangeTeamIdentity;

public class ChangeTeamIdentityCommandHandler(
    IRepository<DomainTeam, TeamId> _repository,
    IUnitOfWork _unitOfWork,
    TimeProvider _timeProvider)
    : ICommandHandler<ChangeTeamIdentityCommand>
{
    public async Task<ErrorOr<Success>> HandleAsync(
        ChangeTeamIdentityCommand command, CancellationToken cancellationToken = default)
    {
        var loadResult = await _repository.GetByIdAsync(command.TeamId, cancellationToken);
        if (loadResult.IsError) return loadResult.Errors;

        var changeResult = loadResult.Value.ChangeIdentity(
            command.City,
            command.Nickname,
            command.Abbreviation,
            command.EffectiveFrom,
            command.ChangeReason,
            _timeProvider);
        if (changeResult.IsError) return changeResult.Errors;

        var commitResult = await _unitOfWork.CommitAsync(cancellationToken);
        if (commitResult.IsError) return commitResult.Errors;

        return Result.Success;
    }
}
