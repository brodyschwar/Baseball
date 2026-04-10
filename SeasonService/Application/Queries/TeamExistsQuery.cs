using SeasonService.Application.Abstractions.Messaging;
using SeasonService.Domain.ValueObjects;

namespace SeasonService.Application.Queries;

public record TeamExistsQuery(TeamId TeamId) : IQuery<bool>;
