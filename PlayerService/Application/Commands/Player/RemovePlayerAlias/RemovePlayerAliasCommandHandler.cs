using ErrorOr;
using PlayerService.Application.Abstractions.Messaging;
using PlayerService.Application.Abstractions.Repositories;
using PlayerService.Domain.ValueObjects;
using DomainPlayer = PlayerService.Domain.Player.Player;

namespace PlayerService.Application.Commands.Player.RemovePlayerAlias;

public class RemovePlayerAliasCommandHandler(
    IRepository<DomainPlayer, PlayerId> _repository,
    IUnitOfWork _unitOfWork,
    TimeProvider _timeProvider)
    : ICommandHandler<RemovePlayerAliasCommand>
{
    public async Task<ErrorOr<Success>> HandleAsync(
        RemovePlayerAliasCommand command, CancellationToken cancellationToken = default)
    {
        var loadResult = await _repository.GetByIdAsync(command.PlayerId, cancellationToken);
        if (loadResult.IsError) return loadResult.Errors;

        var removeResult = loadResult.Value.RemoveAlias(command.AliasId, _timeProvider);
        if (removeResult.IsError) return removeResult.Errors;

        var commitResult = await _unitOfWork.CommitAsync(cancellationToken);
        if (commitResult.IsError) return commitResult.Errors;

        return Result.Success;
    }
}
