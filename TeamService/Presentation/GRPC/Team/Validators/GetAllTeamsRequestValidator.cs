using Baseball.Contracts.Team.V1;
using FluentValidation;

namespace TeamService.Presentation.GRPC.Team.Validators;

public class GetAllTeamsRequestValidator : AbstractValidator<GetAllTeamsRequest>
{
    // No required fields — as_of_date is optional.
}
