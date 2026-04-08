using Baseball.Contracts.Team.V1;
using FluentValidation;
using TeamService.Presentation.Extensions;

namespace TeamService.Presentation.GRPC.Team.Validators;

public class ChangeTeamIdentityRequestValidator : AbstractValidator<ChangeTeamIdentityRequest>
{
    public ChangeTeamIdentityRequestValidator()
    {
        RuleFor(r => r.TeamId).NotEmpty().WithMessage("team_id is required.")
            .Must(id => Guid.TryParse(id, out _)).WithMessage("team_id must be a valid GUID.");

        RuleFor(r => r.Nickname).NotEmpty().WithMessage("nickname is required.");
        RuleFor(r => r.Abbreviation).NotEmpty().WithMessage("abbreviation is required.")
            .MaximumLength(3).WithMessage("abbreviation must be 3 characters or fewer.");

        RuleFor(r => r.EffectiveFrom)
            .Must(d => !d.IsUnset()).WithMessage("effective_from is required.");

        RuleFor(r => r.ChangeReason)
            .NotEqual(IdentityChangeReason.Unspecified).WithMessage("change_reason must be specified.");
    }
}
