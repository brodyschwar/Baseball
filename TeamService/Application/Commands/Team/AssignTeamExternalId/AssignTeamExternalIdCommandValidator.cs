using FluentValidation;

namespace TeamService.Application.Commands.Team.AssignTeamExternalId;

public class AssignTeamExternalIdCommandValidator : AbstractValidator<AssignTeamExternalIdCommand>
{
    public AssignTeamExternalIdCommandValidator()
    {
        RuleFor(c => c.TeamId.Value).NotEqual(Guid.Empty).WithMessage("team_id is required.");
        RuleFor(c => c.ExternalId.Value).NotEmpty().WithMessage("external_id value must not be empty.");
    }
}
