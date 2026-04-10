using ErrorOr;
using SeasonService.Application.Abstractions.Messaging;
using SeasonService.Application.Abstractions.Repositories;
using SeasonService.Domain.ValueObjects;
using DomainGame = SeasonService.Domain.ScheduledGame.ScheduledGame;

namespace SeasonService.Application.ScheduledGame.PostponeGame;

public class PostponeGameCommandHandler(
    IRepository<DomainGame, ScheduledGameId> _gameRepo,
    IUnitOfWork _unitOfWork,
    TimeProvider _timeProvider)
    : ICommandHandler<PostponeGameCommand>
{
    public async Task<ErrorOr<Success>> HandleAsync(
        PostponeGameCommand command, CancellationToken cancellationToken = default)
    {
        var gameResult = await _gameRepo.GetByIdAsync(command.GameId, cancellationToken);
        if (gameResult.IsError) return gameResult.Errors;

        var postponeResult = gameResult.Value.MarkPostponed(_timeProvider);
        if (postponeResult.IsError) return postponeResult.Errors;

        return await _unitOfWork.CommitAsync(cancellationToken);
    }
}
