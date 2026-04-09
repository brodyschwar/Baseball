using Baseball.Contracts.League.V1;
using FluentValidation;

namespace LeagueService.Presentation.GRPC.League.Validators;

public class GetDivisionByIdRequestValidator : AbstractValidator<GetDivisionByIdRequest>
{
    public GetDivisionByIdRequestValidator()
    {
        RuleFor(r => r.DivisionId).NotEmpty().WithMessage("division_id is required.");
    }
}
