using FluentValidation;

namespace TeamService.Application.Commands.Team.ChangeTeamIdentity;

public class ChangeTeamIdentityCommandValidator : AbstractValidator<ChangeTeamIdentityCommand>
{
    public ChangeTeamIdentityCommandValidator()
    {
        RuleFor(c => c.TeamId.Value).NotEqual(Guid.Empty).WithMessage("team_id is required.");
        RuleFor(c => c.Nickname).NotEmpty().MaximumLength(200);
        RuleFor(c => c.Abbreviation).NotEmpty().MaximumLength(10);
        RuleFor(c => c.EffectiveFrom)
            .NotEqual(DateOnly.MinValue).WithMessage("effective_from is required.");
    }
}
