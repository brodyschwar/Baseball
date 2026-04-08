using ErrorOr;
using PlayerService.Application.Abstractions.Messaging;
using PlayerService.Application.Abstractions.Repositories;
using PlayerService.Application.Player;
using PlayerService.Application.Queries.Player.FindPlayerByExternalId;
using PlayerService.Domain.ValueObjects;
using DomainPlayer = PlayerService.Domain.Player.Player;

namespace PlayerService.Application.Commands.Player.AssignPlayerExternalId;

public class AssignPlayerExternalIdCommandHandler(
    IRepository<DomainPlayer, PlayerId> _repository,
    IQueryHandler<FindPlayerByExternalIdQuery, FindPlayerByExternalIdResult> _findByExternalId,
    IUnitOfWork _unitOfWork)
    : ICommandHandler<AssignPlayerExternalIdCommand>
{
    public async Task<ErrorOr<Success>> HandleAsync(
        AssignPlayerExternalIdCommand command, CancellationToken cancellationToken = default)
    {
        var lookup = await _findByExternalId.HandleAsync(
            new FindPlayerByExternalIdQuery(command.ExternalId.Source, command.ExternalId.Value),
            cancellationToken);
        if (lookup.IsError) return lookup.Errors;

        if (lookup.Value.PlayerId is { } owner && !owner.Equals(command.PlayerId))
            return PlayerErrors.ExternalIdConflict(command.ExternalId.Source, command.ExternalId.Value, owner);

        var loadResult = await _repository.GetByIdAsync(command.PlayerId, cancellationToken);
        if (loadResult.IsError) return loadResult.Errors;

        loadResult.Value.AssignExternalId(command.ExternalId);

        var commitResult = await _unitOfWork.CommitAsync(cancellationToken);
        if (commitResult.IsError) return commitResult.Errors;

        return Result.Success;
    }
}
