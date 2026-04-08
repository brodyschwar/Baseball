using Baseball.Contracts.Team.V1;
using FluentValidation;

namespace TeamService.Presentation.GRPC.Team.Validators;

public class AssignTeamExternalIdRequestValidator : AbstractValidator<AssignTeamExternalIdRequest>
{
    public AssignTeamExternalIdRequestValidator()
    {
        RuleFor(r => r.TeamId).NotEmpty().WithMessage("team_id is required.")
            .Must(id => Guid.TryParse(id, out _)).WithMessage("team_id must be a valid GUID.");

        RuleFor(r => r.ExternalId).NotNull().WithMessage("external_id is required.");
        When(r => r.ExternalId is not null, () =>
        {
            RuleFor(r => r.ExternalId.Source)
                .NotEqual(TeamExternalIdSource.Unspecified)
                .WithMessage("external_id.source must be specified.");
            RuleFor(r => r.ExternalId.Value).NotEmpty().WithMessage("external_id.value must not be empty.");
        });
    }
}
