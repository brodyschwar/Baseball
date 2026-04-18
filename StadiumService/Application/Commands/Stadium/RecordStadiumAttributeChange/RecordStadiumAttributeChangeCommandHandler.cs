using ErrorOr;
using StadiumService.Application.Abstractions.Messaging;
using StadiumService.Application.Abstractions.Repositories;
using StadiumService.Domain.ValueObjects;
using DomainStadium = StadiumService.Domain.Stadium.Stadium;

namespace StadiumService.Application.Commands.Stadium.RecordStadiumAttributeChange;

public class RecordStadiumAttributeChangeCommandHandler(
    IRepository<DomainStadium, StadiumId> _repository,
    IUnitOfWork _unitOfWork,
    TimeProvider _timeProvider)
    : ICommandHandler<RecordStadiumAttributeChangeCommand>
{
    public async Task<ErrorOr<Success>> HandleAsync(
        RecordStadiumAttributeChangeCommand command, CancellationToken cancellationToken = default)
    {
        var loadResult = await _repository.GetByIdAsync(command.StadiumId, cancellationToken);
        if (loadResult.IsError) return loadResult.Errors;

        var changeResult = loadResult.Value.RecordAttributeChange(
            command.EffectiveFrom,
            command.PlayingSurface,
            command.RoofType,
            command.Capacity,
            command.Dimensions,
            _timeProvider);
        if (changeResult.IsError) return changeResult.Errors;

        var commitResult = await _unitOfWork.CommitAsync(cancellationToken);
        return commitResult.IsError ? commitResult.Errors : Result.Success;
    }
}
