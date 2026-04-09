using Baseball.Contracts.League.V1;
using FluentValidation;

namespace LeagueService.Presentation.GRPC.League.Validators;

public class RegisterLeagueRequestValidator : AbstractValidator<RegisterLeagueRequest>
{
    public RegisterLeagueRequestValidator()
    {
        RuleFor(r => r.Name).NotEmpty().WithMessage("name is required.");
        RuleFor(r => r.Abbreviation).NotEmpty().WithMessage("abbreviation is required.");
    }
}
