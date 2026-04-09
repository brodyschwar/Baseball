using ErrorOr;
using LeagueService.Application.Abstractions.Messaging;
using LeagueService.Application.Abstractions.Repositories;
using LeagueService.Domain.ValueObjects;
using DomainLeague = LeagueService.Domain.League.League;

namespace LeagueService.Application.Commands.League.DeactivateLeagueStructure;

public class DeactivateLeagueStructureCommandHandler(
    IRepository<DomainLeague, LeagueId> _repository,
    IUnitOfWork _unitOfWork,
    TimeProvider _timeProvider)
    : ICommandHandler<DeactivateLeagueStructureCommand>
{
    public async Task<ErrorOr<Success>> HandleAsync(
        DeactivateLeagueStructureCommand command, CancellationToken cancellationToken = default)
    {
        var loadResult = await _repository.GetByIdAsync(command.LeagueId, cancellationToken);
        if (loadResult.IsError) return loadResult.Errors;

        var deactivateResult = loadResult.Value.DeactivateLeagueStructure(
            command.StructureId, command.EffectiveTo, _timeProvider);
        if (deactivateResult.IsError) return deactivateResult.Errors;

        var commitResult = await _unitOfWork.CommitAsync(cancellationToken);
        if (commitResult.IsError) return commitResult.Errors;

        return Result.Success;
    }
}
