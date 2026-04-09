using FluentValidation;

namespace TeamService.Application.Commands.Team.AddTeamAlias;

public class AddTeamAliasCommandValidator : AbstractValidator<AddTeamAliasCommand>
{
    public AddTeamAliasCommandValidator()
    {
        RuleFor(c => c.TeamId.Value).NotEqual(Guid.Empty).WithMessage("team_id is required.");
        RuleFor(c => c.Value).NotEmpty().MaximumLength(500);
    }
}
