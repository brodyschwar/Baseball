using SeasonService.Application.Abstractions.Messaging;
using SeasonService.Domain.ValueObjects;

namespace SeasonService.Application.Queries;

public record AnyGamesForTeamInSeasonQuery(TeamId TeamId, SeasonId SeasonId) : IQuery<bool>;
