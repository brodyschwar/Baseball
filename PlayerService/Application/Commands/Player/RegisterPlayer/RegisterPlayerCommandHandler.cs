using ErrorOr;
using PlayerService.Application.Abstractions.Messaging;
using PlayerService.Application.Abstractions.Repositories;
using PlayerService.Application.Player;
using PlayerService.Domain.ValueObjects;
using DomainPlayer = PlayerService.Domain.Player.Player;

namespace PlayerService.Application.Commands.Player.RegisterPlayer;

public class RegisterPlayerCommandHandler(
    IRepository<DomainPlayer, PlayerId> _repository,
    IUnitOfWork _unitOfWork,
    TimeProvider _timeProvider)
    : ICommandHandler<RegisterPlayerCommand, PlayerId>
{

    public async Task<ErrorOr<PlayerId>> HandleAsync(
        RegisterPlayerCommand command, CancellationToken cancellationToken = default)
    {
        var registerResult = DomainPlayer.Register(
            command.Name,
            command.DateOfBirth,
            command.BirthCity,
            command.BattingHandedness,
            command.ThrowingHandedness,
            command.HeightInches,
            command.DebutDate,
            statusEffectiveFrom: null,
            externalIds: command.InitialExternalIds,
            timeProvider: _timeProvider);
        if (registerResult.IsError) return registerResult.Errors;
        var player = registerResult.Value;

        var addResult = await _repository.AddAsync(player, cancellationToken);
        if (addResult.IsError) return addResult.Errors;

        var commitResult = await _unitOfWork.CommitAsync(cancellationToken);
        if (commitResult.IsError)
        {
            if (commitResult.Errors.Any(e => e.Code == IUnitOfWork.UniqueViolationCode))
                return PlayerErrors.ExternalIdConflict(command.InitialExternalIds);

            return commitResult.Errors;
        }

        return player.Id;
    }
}
