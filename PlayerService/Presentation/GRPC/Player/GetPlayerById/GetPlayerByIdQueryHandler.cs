using Baseball.Contracts.Player.V1;
using ErrorOr;
using Microsoft.EntityFrameworkCore;
using PlayerService.Application.Abstractions.Messaging;
using PlayerService.Application.Player;
using PlayerService.Domain.ValueObjects;
using PlayerService.Infrastructure.Abstractions;
using PlayerService.Infrastructure.Persistence.PersistenceModels;
using PlayerService.Presentation.Abstractions;
using ProtoPlayer = Baseball.Contracts.Player.V1.Player;

namespace PlayerService.Presentation.GRPC.Player.GetPlayerById;

public class GetPlayerByIdQueryHandler(
    IPlayerDbQueryContext _db,
    ITranslator<PlayerPersistenceModel, ProtoPlayer> _translator)
    : IQueryHandler<GetPlayerByIdQuery, GetPlayerByIdResponse>
{
    public async Task<ErrorOr<GetPlayerByIdResponse>> HandleAsync(
        GetPlayerByIdQuery query, CancellationToken cancellationToken = default)
    {
        var model = await _db.Players
            .Include(p => p.Aliases)
            .Include(p => p.StatusPeriods)
            .Include(p => p.ExternalIds)
            .FirstOrDefaultAsync(p => p.Id == query.PlayerId, cancellationToken);

        if (model is null) return PlayerErrors.NotFound(PlayerId.FromGuid(query.PlayerId));

        return new GetPlayerByIdResponse { Player = _translator.Translate(model) };
    }
}
