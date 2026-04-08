using ErrorOr;
using PlayerService.Application.Abstractions.Messaging;
using PlayerService.Application.Abstractions.Repositories;
using PlayerService.Domain.ValueObjects;
using DomainPlayer = PlayerService.Domain.Player.Player;

namespace PlayerService.Application.Commands.Player.UpdatePlayerCoreAttributes;

public class UpdatePlayerCoreAttributesCommandHandler(
    IRepository<DomainPlayer, PlayerId> _repository,
    IUnitOfWork _unitOfWork,
    TimeProvider _timeProvider)
    : ICommandHandler<UpdatePlayerCoreAttributesCommand>
{
    public async Task<ErrorOr<Success>> HandleAsync(
        UpdatePlayerCoreAttributesCommand command, CancellationToken cancellationToken = default)
    {
        var loadResult = await _repository.GetByIdAsync(command.PlayerId, cancellationToken);
        if (loadResult.IsError) return loadResult.Errors;

        var updateResult = loadResult.Value.UpdateCoreAttributes(
            newName: command.Name,
            newBirthCity: command.BirthCity,
            newHeightInches: command.HeightInches,
            newDebutDate: command.DebutDate,
            timeProvider: _timeProvider);
        if (updateResult.IsError) return updateResult.Errors;

        var commitResult = await _unitOfWork.CommitAsync(cancellationToken);
        if (commitResult.IsError) return commitResult.Errors;

        return Result.Success;
    }
}
