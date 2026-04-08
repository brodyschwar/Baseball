using Baseball.Contracts.Player.V1;
using PlayerService.Application.Abstractions.Messaging;

namespace PlayerService.Presentation.GRPC.Player.GetPlayerStatusHistory;

public record GetPlayerStatusHistoryQuery(Guid PlayerId) : IQuery<GetPlayerStatusHistoryResponse>;
