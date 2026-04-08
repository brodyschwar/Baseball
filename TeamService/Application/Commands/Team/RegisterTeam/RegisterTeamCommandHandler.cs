using ErrorOr;
using TeamService.Application.Abstractions.Messaging;
using TeamService.Application.Abstractions.Repositories;
using TeamService.Application.Team;
using TeamService.Domain.ValueObjects;
using DomainTeam = TeamService.Domain.Team.Team;

namespace TeamService.Application.Commands.Team.RegisterTeam;

public class RegisterTeamCommandHandler(
    IRepository<DomainTeam, TeamId> _repository,
    IUnitOfWork _unitOfWork,
    TimeProvider _timeProvider)
    : ICommandHandler<RegisterTeamCommand, TeamId>
{
    public async Task<ErrorOr<TeamId>> HandleAsync(
        RegisterTeamCommand command, CancellationToken cancellationToken = default)
    {
        var registerResult = DomainTeam.Register(
            command.City,
            command.Nickname,
            command.Abbreviation,
            command.EffectiveFrom,
            command.InitialExternalIds,
            _timeProvider);
        if (registerResult.IsError) return registerResult.Errors;
        var team = registerResult.Value;

        var addResult = await _repository.AddAsync(team, cancellationToken);
        if (addResult.IsError) return addResult.Errors;

        var commitResult = await _unitOfWork.CommitAsync(cancellationToken);
        if (commitResult.IsError)
        {
            if (commitResult.Errors.Any(e => e.Code == IUnitOfWork.UniqueViolationCode))
                return TeamErrors.ExternalIdConflict(command.InitialExternalIds);

            return commitResult.Errors;
        }

        return team.Id;
    }
}
