using Baseball.Contracts.Team.V1;
using FluentValidation;
using TeamService.Presentation.Extensions;

namespace TeamService.Presentation.GRPC.Team.Validators;

public class GetTeamIdentityOnRequestValidator : AbstractValidator<GetTeamIdentityOnRequest>
{
    public GetTeamIdentityOnRequestValidator()
    {
        RuleFor(r => r.TeamId).NotEmpty().WithMessage("team_id is required.")
            .Must(id => Guid.TryParse(id, out _)).WithMessage("team_id must be a valid GUID.");

        RuleFor(r => r.Date)
            .Must(d => !d.IsUnset()).WithMessage("date is required.");
    }
}
