using ErrorOr;
using StadiumService.Application.Abstractions.Messaging;
using StadiumService.Application.Abstractions.Repositories;
using StadiumService.Application.Stadium;
using StadiumService.Domain.ValueObjects;
using DomainStadium = StadiumService.Domain.Stadium.Stadium;

namespace StadiumService.Application.Commands.Stadium.AssignStadiumExternalId;

public class AssignStadiumExternalIdCommandHandler(
    IRepository<DomainStadium, StadiumId> _repository,
    IUnitOfWork _unitOfWork,
    TimeProvider _timeProvider)
    : ICommandHandler<AssignStadiumExternalIdCommand>
{
    /// <summary>
    /// Cross-stadium <c>(source, value)</c> uniqueness is enforced by the
    /// <c>ux_stadium_external_ids_source_value</c> index. We rely on the database to
    /// atomically reject duplicate assignments — the aggregate enforces same-stadium
    /// invariants (idempotence on identical assignment, one value per source).
    /// </summary>
    public async Task<ErrorOr<Success>> HandleAsync(
        AssignStadiumExternalIdCommand command, CancellationToken cancellationToken = default)
    {
        var loadResult = await _repository.GetByIdAsync(command.StadiumId, cancellationToken);
        if (loadResult.IsError) return loadResult.Errors;

        var assignResult = loadResult.Value.AssignExternalId(command.ExternalId, _timeProvider);
        if (assignResult.IsError) return assignResult.Errors;

        var commitResult = await _unitOfWork.CommitAsync(cancellationToken);
        if (commitResult.IsError)
        {
            if (commitResult.Errors.Any(e => e.Code == IUnitOfWork.UniqueViolationCode))
                return StadiumErrors.ExternalIdConflict(command.ExternalId.Source, command.ExternalId.Value);

            return commitResult.Errors;
        }

        return Result.Success;
    }
}
