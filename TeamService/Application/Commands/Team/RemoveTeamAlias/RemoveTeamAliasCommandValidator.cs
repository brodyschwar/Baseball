using FluentValidation;

namespace TeamService.Application.Commands.Team.RemoveTeamAlias;

public class RemoveTeamAliasCommandValidator : AbstractValidator<RemoveTeamAliasCommand>
{
    public RemoveTeamAliasCommandValidator()
    {
        RuleFor(c => c.TeamId.Value).NotEqual(Guid.Empty).WithMessage("team_id is required.");
        RuleFor(c => c.AliasId.Value).NotEqual(Guid.Empty).WithMessage("alias_id is required.");
    }
}
