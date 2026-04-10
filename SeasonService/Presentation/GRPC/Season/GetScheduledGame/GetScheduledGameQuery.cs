using Baseball.Contracts.Season.V1;
using SeasonService.Application.Abstractions.Messaging;

namespace SeasonService.Presentation.GRPC.Season.GetScheduledGame;

public record GetScheduledGameQuery(Guid GameId) : IQuery<GetScheduledGameResponse>;
