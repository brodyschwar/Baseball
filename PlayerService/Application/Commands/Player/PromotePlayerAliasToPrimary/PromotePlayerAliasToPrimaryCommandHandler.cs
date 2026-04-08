using ErrorOr;
using PlayerService.Application.Abstractions.Messaging;
using PlayerService.Application.Abstractions.Repositories;
using PlayerService.Domain.ValueObjects;
using DomainPlayer = PlayerService.Domain.Player.Player;

namespace PlayerService.Application.Commands.Player.PromotePlayerAliasToPrimary;

public class PromotePlayerAliasToPrimaryCommandHandler(
    IRepository<DomainPlayer, PlayerId> _repository,
    IUnitOfWork _unitOfWork,
    TimeProvider _timeProvider)
    : ICommandHandler<PromotePlayerAliasToPrimaryCommand>
{
    public async Task<ErrorOr<Success>> HandleAsync(
        PromotePlayerAliasToPrimaryCommand command, CancellationToken cancellationToken = default)
    {
        var loadResult = await _repository.GetByIdAsync(command.PlayerId, cancellationToken);
        if (loadResult.IsError) return loadResult.Errors;

        var promoteResult = loadResult.Value.PromoteAliasToPrimary(command.AliasId, _timeProvider);
        if (promoteResult.IsError) return promoteResult.Errors;

        var commitResult = await _unitOfWork.CommitAsync(cancellationToken);
        if (commitResult.IsError) return commitResult.Errors;

        return Result.Success;
    }
}
