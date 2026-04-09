using StadiumService.Application.Abstractions.Messaging;
using StadiumService.Domain.ValueObjects;

namespace StadiumService.Application.Queries.Stadium.WasStadiumActiveOn;

/// <summary>
/// Hot-path query: returns true if the stadium was active on the given date.
/// Active means <c>openedOn &lt;= date AND (closedOn IS NULL OR closedOn &gt; date)</c>.
/// Implemented as a projection — never loads the full aggregate.
/// Called by Season Service for every ScheduleGame command.
/// </summary>
public record WasStadiumActiveOnQuery(
    StadiumId StadiumId,
    DateOnly Date) : IQuery<bool>;
