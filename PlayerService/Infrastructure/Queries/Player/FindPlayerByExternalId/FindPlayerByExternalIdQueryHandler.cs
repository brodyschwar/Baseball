using ErrorOr;
using Microsoft.EntityFrameworkCore;
using PlayerService.Application.Abstractions.Messaging;
using PlayerService.Application.Queries.Player.FindPlayerByExternalId;
using PlayerService.Domain.ValueObjects;
using PlayerService.Infrastructure.Abstractions;

namespace PlayerService.Infrastructure.Queries.Player.FindPlayerByExternalId;

public class FindPlayerByExternalIdQueryHandler(IPlayerDbQueryContext _db)
    : IQueryHandler<FindPlayerByExternalIdQuery, FindPlayerByExternalIdResult>
{
    public async Task<ErrorOr<FindPlayerByExternalIdResult>> HandleAsync(
        FindPlayerByExternalIdQuery query, CancellationToken cancellationToken = default)
    {
        var sourceInt = (int)query.Source;
        var playerId = await _db.PlayerExternalIds
            .Where(e => e.Source == sourceInt && e.Value == query.Value)
            .Select(e => (Guid?)e.PlayerId)
            .FirstOrDefaultAsync(cancellationToken);

        return new FindPlayerByExternalIdResult(
            playerId.HasValue ? PlayerId.FromGuid(playerId.Value) : null);
    }
}
