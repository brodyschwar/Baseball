using SeasonService.Application.Abstractions.Messaging;
using SeasonService.Domain.ValueObjects;

namespace SeasonService.Application.Queries;

public record GetDivisionQuery(DivisionId DivisionId) : IQuery<DivisionDetail>;
