using ErrorOr;
using PlayerService.Application.Abstractions.Messaging;
using PlayerService.Application.Abstractions.Repositories;
using PlayerService.Domain.ValueObjects;
using DomainPlayer = PlayerService.Domain.Player.Player;

namespace PlayerService.Application.Commands.Player.ChangePlayerStatus;

public class ChangePlayerStatusCommandHandler(
    IRepository<DomainPlayer, PlayerId> _repository,
    IUnitOfWork _unitOfWork,
    TimeProvider _timeProvider)
    : ICommandHandler<ChangePlayerStatusCommand>
{
    public async Task<ErrorOr<Success>> HandleAsync(
        ChangePlayerStatusCommand command, CancellationToken cancellationToken = default)
    {
        var loadResult = await _repository.GetByIdAsync(command.PlayerId, cancellationToken);
        if (loadResult.IsError) return loadResult.Errors;

        var changeResult = loadResult.Value.ChangeStatus(command.NewStatus, command.EffectiveFrom, _timeProvider);
        if (changeResult.IsError) return changeResult.Errors;

        var commitResult = await _unitOfWork.CommitAsync(cancellationToken);
        if (commitResult.IsError) return commitResult.Errors;

        return Result.Success;
    }
}
