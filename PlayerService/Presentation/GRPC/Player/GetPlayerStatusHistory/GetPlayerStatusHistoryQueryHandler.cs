using Baseball.Contracts.Player.V1;
using ErrorOr;
using Microsoft.EntityFrameworkCore;
using PlayerService.Application.Abstractions.Messaging;
using PlayerService.Application.Player;
using PlayerService.Domain.ValueObjects;
using PlayerService.Infrastructure.Abstractions;
using PlayerService.Infrastructure.Persistence.PersistenceModels;
using PlayerService.Presentation.Abstractions;
using ProtoPeriod = Baseball.Contracts.Player.V1.PlayerStatusPeriod;

namespace PlayerService.Presentation.GRPC.Player.GetPlayerStatusHistory;

public class GetPlayerStatusHistoryQueryHandler(
    IPlayerDbQueryContext _db,
    ITranslator<PlayerStatusPeriodPersistenceModel, ProtoPeriod> _translator)
    : IQueryHandler<GetPlayerStatusHistoryQuery, GetPlayerStatusHistoryResponse>
{
    public async Task<ErrorOr<GetPlayerStatusHistoryResponse>> HandleAsync(
        GetPlayerStatusHistoryQuery query, CancellationToken cancellationToken = default)
    {
        var exists = await _db.Players.AnyAsync(p => p.Id == query.PlayerId, cancellationToken);
        if (!exists) return PlayerErrors.NotFound(PlayerId.FromGuid(query.PlayerId));

        var periods = await _db.PlayerStatusPeriods
            .Where(p => p.PlayerId == query.PlayerId)
            .OrderBy(p => p.EffectiveFrom)
            .ToListAsync(cancellationToken);

        var response = new GetPlayerStatusHistoryResponse();
        response.Periods.AddRange(periods.Select(_translator.Translate));
        return response;
    }
}
