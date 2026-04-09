using Baseball.Contracts.Stadium.V1;
using StadiumService.Application.Abstractions.Messaging;

namespace StadiumService.Presentation.GRPC.Stadium.GetAllStadiums;

public record GetAllStadiumsQuery(bool IncludeClosedStadiums) : IQuery<GetAllStadiumsResponse>;
