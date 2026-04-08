using Baseball.Contracts.Team.V1;
using FluentValidation;

namespace TeamService.Presentation.GRPC.Team.Validators;

public class RemoveTeamExternalIdRequestValidator : AbstractValidator<RemoveTeamExternalIdRequest>
{
    public RemoveTeamExternalIdRequestValidator()
    {
        RuleFor(r => r.TeamId).NotEmpty().WithMessage("team_id is required.")
            .Must(id => Guid.TryParse(id, out _)).WithMessage("team_id must be a valid GUID.");

        RuleFor(r => r.Source)
            .NotEqual(TeamExternalIdSource.Unspecified)
            .WithMessage("source must be specified.");
    }
}
