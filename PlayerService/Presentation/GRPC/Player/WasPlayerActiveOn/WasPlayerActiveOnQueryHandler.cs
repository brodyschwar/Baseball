using Baseball.Contracts.Player.V1;
using ErrorOr;
using Microsoft.EntityFrameworkCore;
using PlayerService.Application.Abstractions.Messaging;
using PlayerService.Application.Player;
using PlayerService.Domain.ValueObjects;
using DomainPlayerStatus = PlayerService.Domain.Enums.PlayerStatus;
using PlayerService.Infrastructure.Abstractions;
using PlayerService.Presentation.Extensions;

namespace PlayerService.Presentation.GRPC.Player.WasPlayerActiveOn;

public class WasPlayerActiveOnQueryHandler(IPlayerDbQueryContext _db)
    : IQueryHandler<WasPlayerActiveOnQuery, WasPlayerActiveOnResponse>
{
    public async Task<ErrorOr<WasPlayerActiveOnResponse>> HandleAsync(
        WasPlayerActiveOnQuery query, CancellationToken cancellationToken = default)
    {
        var exists = await _db.Players.AnyAsync(p => p.Id == query.PlayerId, cancellationToken);
        if (!exists) return PlayerErrors.NotFound(PlayerId.FromGuid(query.PlayerId));

        var period = await _db.PlayerStatusPeriods
            .Where(p => p.PlayerId == query.PlayerId
                        && p.EffectiveFrom <= query.Date
                        && (p.EffectiveTo == null || query.Date < p.EffectiveTo))
            .Select(p => new { p.Status })
            .FirstOrDefaultAsync(cancellationToken);

        if (period is null)
        {
            return new WasPlayerActiveOnResponse
            {
                WasActive    = false,
                StatusOnDate = Baseball.Contracts.Player.V1.PlayerStatus.Unspecified
            };
        }

        var domainStatus = (DomainPlayerStatus)period.Status;
        return new WasPlayerActiveOnResponse
        {
            WasActive    = domainStatus == DomainPlayerStatus.Active,
            StatusOnDate = domainStatus.ToProto()
        };
    }
}
