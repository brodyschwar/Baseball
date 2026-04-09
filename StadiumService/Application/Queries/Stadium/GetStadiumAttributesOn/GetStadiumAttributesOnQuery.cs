using StadiumService.Application.Abstractions.Messaging;
using StadiumService.Domain.ValueObjects;

namespace StadiumService.Application.Queries.Stadium.GetStadiumAttributesOn;

/// <summary>
/// Returns the stadium's physical attributes if it was active on the given date.
/// Returns <c>Error.NotFound</c> if the stadium did not exist or was not active on
/// that date (i.e. <c>date &lt; openedOn OR date &gt;= closedOn</c>).
/// NOTE: the service does not track intra-lifetime attribute history; the current
/// record is returned for any date within the stadium's operational period.
/// </summary>
public record GetStadiumAttributesOnQuery(
    StadiumId StadiumId,
    DateOnly Date) : IQuery<StadiumAttributesResult>;
