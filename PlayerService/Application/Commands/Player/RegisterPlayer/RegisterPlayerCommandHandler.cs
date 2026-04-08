using ErrorOr;
using PlayerService.Application.Abstractions.Messaging;
using PlayerService.Application.Abstractions.Repositories;
using PlayerService.Application.Player;
using PlayerService.Application.Queries.Player.FindPlayerByExternalId;
using PlayerService.Domain.ValueObjects;
using DomainPlayer = PlayerService.Domain.Player.Player;

namespace PlayerService.Application.Commands.Player.RegisterPlayer;

public class RegisterPlayerCommandHandler(
    IRepository<DomainPlayer, PlayerId> _repository,
    IQueryHandler<FindPlayerByExternalIdQuery, FindPlayerByExternalIdResult> _findByExternalId,
    IUnitOfWork _unitOfWork)
    : ICommandHandler<RegisterPlayerCommand, PlayerId>
{
    public async Task<ErrorOr<PlayerId>> HandleAsync(
        RegisterPlayerCommand command, CancellationToken cancellationToken = default)
    {
        // Cross-player uniqueness on (Source, Value) — checked before mutating state.
        foreach (var externalId in command.InitialExternalIds)
        {
            var lookup = await _findByExternalId.HandleAsync(
                new FindPlayerByExternalIdQuery(externalId.Source, externalId.Value),
                cancellationToken);
            if (lookup.IsError) return lookup.Errors;
            if (lookup.Value.PlayerId is { } owner)
                return PlayerErrors.ExternalIdConflict(externalId.Source, externalId.Value, owner);
        }

        var player = DomainPlayer.Register(
            command.Name,
            command.DateOfBirth,
            command.BirthCity,
            command.BattingHandedness,
            command.ThrowingHandedness,
            command.HeightInches,
            command.DebutDate,
            statusEffectiveFrom: null,
            externalIds: command.InitialExternalIds);

        var addResult = await _repository.AddAsync(player, cancellationToken);
        if (addResult.IsError) return addResult.Errors;

        var commitResult = await _unitOfWork.CommitAsync(cancellationToken);
        if (commitResult.IsError) return commitResult.Errors;

        return player.Id;
    }
}
