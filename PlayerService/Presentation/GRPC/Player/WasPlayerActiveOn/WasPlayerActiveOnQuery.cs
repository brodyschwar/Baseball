using Baseball.Contracts.Player.V1;
using PlayerService.Application.Abstractions.Messaging;

namespace PlayerService.Presentation.GRPC.Player.WasPlayerActiveOn;

public record WasPlayerActiveOnQuery(Guid PlayerId, DateOnly Date) : IQuery<WasPlayerActiveOnResponse>;
