using Baseball.Contracts.Player.V1;
using ErrorOr;
using Microsoft.EntityFrameworkCore;
using PlayerService.Application.Abstractions.Messaging;
using PlayerService.Infrastructure.Abstractions;
using PlayerService.Infrastructure.Persistence.PersistenceModels;
using PlayerService.Presentation.Abstractions;
using ProtoPlayer = Baseball.Contracts.Player.V1.Player;

namespace PlayerService.Presentation.GRPC.Player.GetPlayersByIds;

public class GetPlayersByIdsQueryHandler(
    IPlayerDbQueryContext _db,
    ITranslator<PlayerPersistenceModel, ProtoPlayer> _translator)
    : IQueryHandler<GetPlayersByIdsQuery, GetPlayersByIdsResponse>
{
    public async Task<ErrorOr<GetPlayersByIdsResponse>> HandleAsync(
        GetPlayersByIdsQuery query, CancellationToken cancellationToken = default)
    {
        var ids = query.PlayerIds.ToArray();
        var models = await _db.Players
            .Where(p => ids.Contains(p.Id))
            .Include(p => p.Aliases)
            .Include(p => p.StatusPeriods)
            .Include(p => p.ExternalIds)
            .ToListAsync(cancellationToken);

        var response = new GetPlayersByIdsResponse();
        response.Players.AddRange(models.Select(_translator.Translate));
        return response;
    }
}
