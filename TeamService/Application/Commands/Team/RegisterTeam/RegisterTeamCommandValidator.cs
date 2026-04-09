using FluentValidation;

namespace TeamService.Application.Commands.Team.RegisterTeam;

public class RegisterTeamCommandValidator : AbstractValidator<RegisterTeamCommand>
{
    public RegisterTeamCommandValidator()
    {
        RuleFor(c => c.Nickname).NotEmpty().MaximumLength(200);
        RuleFor(c => c.Abbreviation).NotEmpty().MaximumLength(10);
        RuleFor(c => c.EffectiveFrom)
            .NotEqual(DateOnly.MinValue).WithMessage("effective_from is required.");
        RuleForEach(c => c.InitialExternalIds).ChildRules(child =>
            child.RuleFor(e => e.Value).NotEmpty().WithMessage("external id value must not be empty."));
    }
}
