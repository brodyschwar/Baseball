using Baseball.Contracts.Season.V1;
using ErrorOr;
using Microsoft.EntityFrameworkCore;
using SeasonService.Application.Abstractions.Messaging;
using SeasonService.Infrastructure.Abstractions;
using SeasonService.Presentation.Extensions;

namespace SeasonService.Presentation.GRPC.Season.GetScheduledGame;

public class GetScheduledGameQueryHandler(ISeasonDbQueryContext _db)
    : IQueryHandler<GetScheduledGameQuery, GetScheduledGameResponse>
{
    public async Task<ErrorOr<GetScheduledGameResponse>> HandleAsync(
        GetScheduledGameQuery query, CancellationToken cancellationToken = default)
    {
        var game = await _db.ScheduledGames
            .FirstOrDefaultAsync(g => g.Id == query.GameId, cancellationToken);

        if (game is null)
            return Error.NotFound("ScheduledGame.NotFound",
                $"Scheduled game {query.GameId} not found.");

        return new GetScheduledGameResponse { Game = game.ToProto() };
    }
}
