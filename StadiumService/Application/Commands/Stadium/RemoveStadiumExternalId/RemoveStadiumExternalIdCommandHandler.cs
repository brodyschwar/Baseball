using ErrorOr;
using StadiumService.Application.Abstractions.Messaging;
using StadiumService.Application.Abstractions.Repositories;
using StadiumService.Domain.ValueObjects;
using DomainStadium = StadiumService.Domain.Stadium.Stadium;

namespace StadiumService.Application.Commands.Stadium.RemoveStadiumExternalId;

public class RemoveStadiumExternalIdCommandHandler(
    IRepository<DomainStadium, StadiumId> _repository,
    IUnitOfWork _unitOfWork,
    TimeProvider _timeProvider)
    : ICommandHandler<RemoveStadiumExternalIdCommand>
{
    public async Task<ErrorOr<Success>> HandleAsync(
        RemoveStadiumExternalIdCommand command, CancellationToken cancellationToken = default)
    {
        var loadResult = await _repository.GetByIdAsync(command.StadiumId, cancellationToken);
        if (loadResult.IsError) return loadResult.Errors;

        var removeResult = loadResult.Value.RemoveExternalId(command.Source, _timeProvider);
        if (removeResult.IsError) return removeResult.Errors;

        var commitResult = await _unitOfWork.CommitAsync(cancellationToken);
        return commitResult.IsError ? commitResult.Errors : Result.Success;
    }
}
