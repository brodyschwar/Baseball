using SeasonService.Application.Abstractions.Messaging;
using SeasonService.Domain.ValueObjects;

namespace SeasonService.Application.Queries;

public record WasStadiumActiveOnQuery(StadiumId StadiumId, DateOnly Date) : IQuery<bool>;
