using ErrorOr;
using PlayerService.Application.Abstractions.Messaging;
using PlayerService.Application.Abstractions.Repositories;
using PlayerService.Domain.ValueObjects;
using DomainPlayer = PlayerService.Domain.Player.Player;

namespace PlayerService.Application.Commands.Player.AddPlayerAlias;

public class AddPlayerAliasCommandHandler(
    IRepository<DomainPlayer, PlayerId> _repository,
    IUnitOfWork _unitOfWork)
    : ICommandHandler<AddPlayerAliasCommand, PlayerAliasId>
{
    public async Task<ErrorOr<PlayerAliasId>> HandleAsync(
        AddPlayerAliasCommand command, CancellationToken cancellationToken = default)
    {
        var loadResult = await _repository.GetByIdAsync(command.PlayerId, cancellationToken);
        if (loadResult.IsError) return loadResult.Errors;

        var aliasId = loadResult.Value.AddAlias(command.Value, command.Source);

        var commitResult = await _unitOfWork.CommitAsync(cancellationToken);
        if (commitResult.IsError) return commitResult.Errors;

        return aliasId;
    }
}
