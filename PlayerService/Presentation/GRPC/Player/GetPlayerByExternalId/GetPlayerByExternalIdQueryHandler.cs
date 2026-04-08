using Baseball.Contracts.Player.V1;
using ErrorOr;
using Microsoft.EntityFrameworkCore;
using PlayerService.Application.Abstractions.Messaging;
using PlayerService.Infrastructure.Abstractions;
using PlayerService.Infrastructure.Persistence.PersistenceModels;
using PlayerService.Presentation.Abstractions;
using ProtoPlayer = Baseball.Contracts.Player.V1.Player;

namespace PlayerService.Presentation.GRPC.Player.GetPlayerByExternalId;

public class GetPlayerByExternalIdQueryHandler(
    IPlayerDbQueryContext _db,
    ITranslator<PlayerPersistenceModel, ProtoPlayer> _translator)
    : IQueryHandler<GetPlayerByExternalIdQuery, GetPlayerByExternalIdResponse>
{
    public async Task<ErrorOr<GetPlayerByExternalIdResponse>> HandleAsync(
        GetPlayerByExternalIdQuery query, CancellationToken cancellationToken = default)
    {
        var sourceInt = (int)query.Source;

        var playerId = await _db.PlayerExternalIds
            .Where(e => e.Source == sourceInt && e.Value == query.Value)
            .Select(e => (Guid?)e.PlayerId)
            .FirstOrDefaultAsync(cancellationToken);

        if (playerId is null)
            return Error.NotFound(
                "Player.NotFound",
                $"No player found with external id ({query.Source}, {query.Value}).");

        var model = await _db.Players
            .Where(p => p.Id == playerId.Value)
            .Include(p => p.Aliases)
            .Include(p => p.StatusPeriods)
            .Include(p => p.ExternalIds)
            .FirstAsync(cancellationToken);

        return new GetPlayerByExternalIdResponse { Player = _translator.Translate(model) };
    }
}
