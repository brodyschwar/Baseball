using SeasonService.Application.Abstractions.Messaging;
using SeasonService.Domain.ValueObjects;

namespace SeasonService.Application.Queries;

public record DoesSeasonContainTeamQuery(SeasonId SeasonId, TeamId TeamId) : IQuery<bool>;
