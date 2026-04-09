using ErrorOr;
using Microsoft.EntityFrameworkCore;
using StadiumService.Application.Abstractions.Messaging;
using StadiumService.Application.Queries.Stadium.WasStadiumActiveOn;
using StadiumService.Infrastructure.Abstractions;

namespace StadiumService.Infrastructure.Queries.Stadium.WasStadiumActiveOn;

/// <summary>
/// Projection query: selects only <c>opened_on</c> and <c>closed_on</c> — never
/// loads the full aggregate. This is the hot path called by the Season Service for
/// every ScheduleGame command.
/// </summary>
public class WasStadiumActiveOnQueryHandler(IStadiumDbQueryContext _db)
    : IQueryHandler<WasStadiumActiveOnQuery, bool>
{
    public async Task<ErrorOr<bool>> HandleAsync(
        WasStadiumActiveOnQuery query, CancellationToken cancellationToken = default)
    {
        var stadiumId = query.StadiumId.Value;
        var projection = await _db.Stadiums
            .Where(s => s.Id == stadiumId)
            .Select(s => new { s.OpenedOn, s.ClosedOn })
            .FirstOrDefaultAsync(cancellationToken);

        if (projection is null)
            return false;

        var date = query.Date;
        return projection.OpenedOn <= date
            && (projection.ClosedOn == null || projection.ClosedOn.Value > date);
    }
}
