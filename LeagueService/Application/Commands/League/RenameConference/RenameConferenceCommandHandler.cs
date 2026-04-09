using ErrorOr;
using LeagueService.Application.Abstractions.Messaging;
using LeagueService.Application.Abstractions.Repositories;
using LeagueService.Domain.ValueObjects;
using DomainLeague = LeagueService.Domain.League.League;

namespace LeagueService.Application.Commands.League.RenameConference;

public class RenameConferenceCommandHandler(
    IRepository<DomainLeague, LeagueId> _repository,
    IUnitOfWork _unitOfWork,
    TimeProvider _timeProvider)
    : ICommandHandler<RenameConferenceCommand>
{
    public async Task<ErrorOr<Success>> HandleAsync(
        RenameConferenceCommand command, CancellationToken cancellationToken = default)
    {
        var loadResult = await _repository.GetByIdAsync(command.LeagueId, cancellationToken);
        if (loadResult.IsError) return loadResult.Errors;

        var renameResult = loadResult.Value.RenameConference(command.ConferenceId, command.NewName, _timeProvider);
        if (renameResult.IsError) return renameResult.Errors;

        var commitResult = await _unitOfWork.CommitAsync(cancellationToken);
        if (commitResult.IsError) return commitResult.Errors;

        return Result.Success;
    }
}
