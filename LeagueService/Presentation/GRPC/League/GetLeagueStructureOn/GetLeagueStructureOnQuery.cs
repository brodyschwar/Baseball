using Baseball.Contracts.League.V1;
using LeagueService.Application.Abstractions.Messaging;

namespace LeagueService.Presentation.GRPC.League.GetLeagueStructureOn;

public record GetLeagueStructureOnQuery(
    Guid LeagueId,
    DateOnly AsOfDate) : IQuery<GetLeagueStructureOnResponse>;
