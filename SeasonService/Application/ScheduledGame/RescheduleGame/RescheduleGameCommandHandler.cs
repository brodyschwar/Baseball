using ErrorOr;
using SeasonService.Application.Abstractions.Messaging;
using SeasonService.Application.Abstractions.Repositories;
using SeasonService.Application.Queries;
using SeasonService.Domain.ValueObjects;
using DomainGame = SeasonService.Domain.ScheduledGame.ScheduledGame;

namespace SeasonService.Application.ScheduledGame.RescheduleGame;

public class RescheduleGameCommandHandler(
    IRepository<DomainGame, ScheduledGameId> _gameRepo,
    IUnitOfWork _unitOfWork,
    IQueryHandler<WasStadiumActiveOnQuery, bool> _stadiumActiveOn,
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
        var stadiumCheck = await _stadiumActiveOn.HandleAsync(
            new WasStadiumActiveOnQuery(game.StadiumId, newDate), cancellationToken);
        if (stadiumCheck.IsError) return stadiumCheck.Errors;
        if (!stadiumCheck.Value)
            return Error.Validation("RescheduleGame.StadiumNotActive",
                $"Stadium {game.StadiumId.Value} was not active on {newDate}.");

        var rescheduleResult = game.Reschedule(command.NewScheduledAt, _timeProvider);
        if (rescheduleResult.IsError) return rescheduleResult.Errors;

        return await _unitOfWork.CommitAsync(cancellationToken);
    }
}
