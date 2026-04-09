using FluentValidation;

namespace TeamService.Application.Commands.Team.RemoveTeamExternalId;

public class RemoveTeamExternalIdCommandValidator : AbstractValidator<RemoveTeamExternalIdCommand>
{
    public RemoveTeamExternalIdCommandValidator()
    {
        RuleFor(c => c.TeamId.Value).NotEqual(Guid.Empty).WithMessage("team_id is required.");
    }
}
