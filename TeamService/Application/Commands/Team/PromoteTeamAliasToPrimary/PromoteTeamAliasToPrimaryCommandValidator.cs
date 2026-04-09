using FluentValidation;

namespace TeamService.Application.Commands.Team.PromoteTeamAliasToPrimary;

public class PromoteTeamAliasToPrimaryCommandValidator : AbstractValidator<PromoteTeamAliasToPrimaryCommand>
{
    public PromoteTeamAliasToPrimaryCommandValidator()
    {
        RuleFor(c => c.TeamId.Value).NotEqual(Guid.Empty).WithMessage("team_id is required.");
        RuleFor(c => c.AliasId.Value).NotEqual(Guid.Empty).WithMessage("alias_id is required.");
    }
}
