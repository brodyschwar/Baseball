using ErrorOr;
using PlayerService.Application.Abstractions.Messaging;
using PlayerService.Application.Abstractions.Repositories;
using PlayerService.Domain.ValueObjects;
using DomainPlayer = PlayerService.Domain.Player.Player;

namespace PlayerService.Application.Commands.Player.InsertPlayerStatusPeriod;

public class InsertPlayerStatusPeriodCommandHandler(
    IRepository<DomainPlayer, PlayerId> _repository,
    IUnitOfWork _unitOfWork,
    TimeProvider _timeProvider)
    : ICommandHandler<InsertPlayerStatusPeriodCommand>
{
    public async Task<ErrorOr<Success>> HandleAsync(
        InsertPlayerStatusPeriodCommand command, CancellationToken cancellationToken = default)
    {
        var loadResult = await _repository.GetByIdAsync(command.PlayerId, cancellationToken);
        if (loadResult.IsError) return loadResult.Errors;

        var insertResult = loadResult.Value.InsertStatusPeriod(
            command.Status, command.EffectiveFrom, command.EffectiveTo, _timeProvider);
        if (insertResult.IsError) return insertResult.Errors;

        var commitResult = await _unitOfWork.CommitAsync(cancellationToken);
        if (commitResult.IsError) return commitResult.Errors;

        return Result.Success;
    }
}
