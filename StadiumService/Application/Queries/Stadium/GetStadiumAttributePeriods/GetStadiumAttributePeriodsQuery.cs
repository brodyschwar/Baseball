using StadiumService.Application.Abstractions.Messaging;
using StadiumService.Domain.ValueObjects;

namespace StadiumService.Application.Queries.Stadium.GetStadiumAttributePeriods;

public record GetStadiumAttributePeriodsQuery(StadiumId StadiumId)
    : IQuery<IReadOnlyList<StadiumAttributePeriodResult>>;
