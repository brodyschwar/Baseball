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
    /// <summary>
    /// SQLSTATE-23505 surfaces from <see cref="IUnitOfWork.CommitAsync"/> as a typed
    /// conflict — see <c>UnitOfWork.UniqueViolationCode</c>. We rely on the
    /// <c>ux_player_external_ids_source_value</c> unique index to atomically reject
    /// duplicate <c>(source, value)</c> assignments instead of doing a non-transactional
    /// pre-check (which races under concurrent registrations).
    /// </summary>
    private const string UniqueViolationCode = "Persistence.UniqueViolation";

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
            if (commitResult.Errors.Any(e => e.Code == UniqueViolationCode))
                return PlayerErrors.ExternalIdConflict(command.InitialExternalIds);

            return commitResult.Errors;
        }

        return player.Id;
    }
}
