using Baseball.Contracts.Stadium.V1;
using StadiumService.Application.Abstractions.Messaging;

namespace StadiumService.Presentation.GRPC.Stadium.GetStadiumById;

public record GetStadiumByIdQuery(Guid StadiumId) : IQuery<GetStadiumByIdResponse>;
