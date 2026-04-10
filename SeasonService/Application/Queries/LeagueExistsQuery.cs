using SeasonService.Application.Abstractions.Messaging;
using SeasonService.Domain.ValueObjects;

namespace SeasonService.Application.Queries;

public record LeagueExistsQuery(LeagueId LeagueId) : IQuery<bool>;
