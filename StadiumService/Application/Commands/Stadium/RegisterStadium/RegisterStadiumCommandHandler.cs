using ErrorOr;
using StadiumService.Application.Abstractions.Messaging;
using StadiumService.Application.Abstractions.Repositories;
using StadiumService.Application.Stadium;
using StadiumService.Domain.ValueObjects;
using DomainStadium = StadiumService.Domain.Stadium.Stadium;

namespace StadiumService.Application.Commands.Stadium.RegisterStadium;

public class RegisterStadiumCommandHandler(
    IRepository<DomainStadium, StadiumId> _repository,
    IUnitOfWork _unitOfWork,
    TimeProvider _timeProvider)
    : ICommandHandler<RegisterStadiumCommand, StadiumId>
{
    public async Task<ErrorOr<StadiumId>> HandleAsync(
        RegisterStadiumCommand command, CancellationToken cancellationToken = default)
    {
        var registerResult = DomainStadium.Register(
            command.Name,
            command.Location,
            command.OpenedOn,
            command.Type,
            command.Orientation,
            command.PlayingSurface,
            command.Elevation,
            command.Capacity,
            command.Dimensions,
            command.InitialExternalIds,
            _timeProvider);
        if (registerResult.IsError) return registerResult.Errors;
        var stadium = registerResult.Value;

        var addResult = await _repository.AddAsync(stadium, cancellationToken);
        if (addResult.IsError) return addResult.Errors;

        var commitResult = await _unitOfWork.CommitAsync(cancellationToken);
        if (commitResult.IsError)
        {
            if (commitResult.Errors.Any(e => e.Code == IUnitOfWork.UniqueViolationCode))
            {
                var conflicting = command.InitialExternalIds.FirstOrDefault();
                return conflicting is not null
                    ? StadiumErrors.ExternalIdConflict(conflicting.Source, conflicting.Value)
                    : commitResult.Errors.First();
            }

            return commitResult.Errors;
        }

        return stadium.Id;
    }
}
