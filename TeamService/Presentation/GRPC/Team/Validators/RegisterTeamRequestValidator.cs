using Baseball.Contracts.Team.V1;
using FluentValidation;
using TeamService.Presentation.Extensions;

namespace TeamService.Presentation.GRPC.Team.Validators;

public class RegisterTeamRequestValidator : AbstractValidator<RegisterTeamRequest>
{
    public RegisterTeamRequestValidator()
    {
        RuleFor(r => r.Nickname).NotEmpty().WithMessage("nickname is required.");
        RuleFor(r => r.Abbreviation).NotEmpty().WithMessage("abbreviation is required.")
            .MaximumLength(3).WithMessage("abbreviation must be 3 characters or fewer.");

        RuleFor(r => r.EffectiveFrom)
            .Must(d => !d.IsUnset()).WithMessage("effective_from is required.");

        RuleForEach(r => r.InitialExternalIds).ChildRules(child =>
        {
            child.RuleFor(e => e.Source)
                 .NotEqual(TeamExternalIdSource.Unspecified)
                 .WithMessage("external id source must be specified.");
            child.RuleFor(e => e.Value).NotEmpty().WithMessage("external id value must not be empty.");
        });
    }
}
