using ErrorOr;
using LeagueService.Application.Abstractions.Messaging;
using LeagueService.Application.Abstractions.Repositories;
using LeagueService.Domain.ValueObjects;
using DomainLeague = LeagueService.Domain.League.League;

namespace LeagueService.Application.Commands.League.AddDivision;

public class AddDivisionCommandHandler(
    IRepository<DomainLeague, LeagueId> _repository,
    IUnitOfWork _unitOfWork,
    TimeProvider _timeProvider)
    : ICommandHandler<AddDivisionCommand, DivisionId>
{
    public async Task<ErrorOr<DivisionId>> HandleAsync(
        AddDivisionCommand command, CancellationToken cancellationToken = default)
    {
        var loadResult = await _repository.GetByIdAsync(command.LeagueId, cancellationToken);
        if (loadResult.IsError) return loadResult.Errors;

        var addResult = loadResult.Value.AddDivision(
            command.StructureId, command.ConferenceId, command.Name, _timeProvider);
        if (addResult.IsError) return addResult.Errors;

        var commitResult = await _unitOfWork.CommitAsync(cancellationToken);
        if (commitResult.IsError) return commitResult.Errors;

        return addResult.Value;
    }
}
