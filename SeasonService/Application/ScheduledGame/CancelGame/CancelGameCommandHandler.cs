using ErrorOr;
using SeasonService.Application.Abstractions.Messaging;
using SeasonService.Application.Abstractions.Repositories;

namespace SeasonService.Application.ScheduledGame.CancelGame;

public class CancelGameCommandHandler(
    IScheduledGameRepository _gameRepo,
    IUnitOfWork _unitOfWork,
    TimeProvider _timeProvider)
    : ICommandHandler<CancelGameCommand>
{
    public async Task<ErrorOr<Success>> HandleAsync(
        CancelGameCommand command, CancellationToken cancellationToken = default)
    {
        var gameResult = await _gameRepo.GetByIdAsync(command.GameId, cancellationToken);
        if (gameResult.IsError) return gameResult.Errors;

        var cancelResult = gameResult.Value.Cancel(_timeProvider);
        if (cancelResult.IsError) return cancelResult.Errors;

        return await _unitOfWork.CommitAsync(cancellationToken);
    }
}
