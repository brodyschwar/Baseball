using ErrorOr;
using SeasonService.Application.Abstractions.ExternalServices;
using SeasonService.Application.Abstractions.Messaging;
using SeasonService.Application.Abstractions.Repositories;

namespace SeasonService.Application.ScheduledGame.RescheduleGame;

public class RescheduleGameCommandHandler(
    IScheduledGameRepository _gameRepo,
    IUnitOfWork _unitOfWork,
    IStadiumServiceClient _stadiumClient,
    TimeProvider _timeProvider)
    : ICommandHandler<RescheduleGameCommand>
{
    public async Task<ErrorOr<Success>> HandleAsync(
        RescheduleGameCommand command, CancellationToken cancellationToken = default)
    {
        var gameResult = await _gameRepo.GetByIdAsync(command.GameId, cancellationToken);
        if (gameResult.IsError) return gameResult.Errors;

        var game = gameResult.Value;

        // Verify the stadium is still active on the new date.
        var newDate = DateOnly.FromDateTime(command.NewScheduledAt.UtcDateTime);
        var stadiumCheck = await _stadiumClient.WasStadiumActiveOnAsync(
            game.StadiumId, newDate, cancellationToken);
        if (stadiumCheck.IsError) return stadiumCheck.Errors;
        if (!stadiumCheck.Value)
            return Error.Validation("RescheduleGame.StadiumNotActive",
                $"Stadium {game.StadiumId.Value} was not active on {newDate}.");

        var rescheduleResult = game.Reschedule(command.NewScheduledAt, _timeProvider);
        if (rescheduleResult.IsError) return rescheduleResult.Errors;

        return await _unitOfWork.CommitAsync(cancellationToken);
    }
}
