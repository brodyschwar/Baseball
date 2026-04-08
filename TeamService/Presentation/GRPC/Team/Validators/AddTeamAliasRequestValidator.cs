using Baseball.Contracts.Team.V1;
using FluentValidation;

namespace TeamService.Presentation.GRPC.Team.Validators;

public class AddTeamAliasRequestValidator : AbstractValidator<AddTeamAliasRequest>
{
    public AddTeamAliasRequestValidator()
    {
        RuleFor(r => r.TeamId).NotEmpty().WithMessage("team_id is required.")
            .Must(id => Guid.TryParse(id, out _)).WithMessage("team_id must be a valid GUID.");

        RuleFor(r => r.Value).NotEmpty().WithMessage("value is required.");
    }
}
