using ErrorOr;
using StadiumService.Application.Abstractions.Messaging;
using StadiumService.Application.Abstractions.Repositories;
using StadiumService.Application.Stadium;
using StadiumService.Domain.ValueObjects;
using DomainStadium = StadiumService.Domain.Stadium.Stadium;

namespace StadiumService.Application.Commands.Stadium.UpdateStadiumAttributes;

public class UpdateStadiumAttributesCommandHandler(
    IRepository<DomainStadium, StadiumId> _repository,
    IUnitOfWork _unitOfWork,
    TimeProvider _timeProvider)
    : ICommandHandler<UpdateStadiumAttributesCommand>
{
    public async Task<ErrorOr<Success>> HandleAsync(
        UpdateStadiumAttributesCommand command, CancellationToken cancellationToken = default)
    {
        var loadResult = await _repository.GetByIdAsync(command.StadiumId, cancellationToken);
        if (loadResult.IsError) return loadResult.Errors;

        if (command.Name is not null)
        {
            var renameResult = loadResult.Value.Rename(command.Name, _timeProvider);
            if (renameResult.IsError) return renameResult.Errors;
        }

        var commitResult = await _unitOfWork.CommitAsync(cancellationToken);
        return commitResult.IsError ? commitResult.Errors : Result.Success;
    }
}
