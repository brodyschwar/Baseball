using Baseball.Contracts.Stadium.V1;
using FluentValidation;

namespace StadiumService.Presentation.GRPC.Stadium.Validators;

/// <summary>
/// No required fields on <see cref="GetAllStadiumsRequest"/> — <c>include_closed_stadiums</c>
/// defaults to false if absent.
/// </summary>
public class GetAllStadiumsRequestValidator : AbstractValidator<GetAllStadiumsRequest>
{
}
