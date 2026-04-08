using Baseball.Contracts.Team.V1;
using FluentValidation;

namespace TeamService.Presentation.GRPC.Team.Validators;

public class GetTeamByExternalIdRequestValidator : AbstractValidator<GetTeamByExternalIdRequest>
{
    public GetTeamByExternalIdRequestValidator()
    {
        RuleFor(r => r.Source)
            .NotEqual(TeamExternalIdSource.Unspecified)
            .WithMessage("source must be specified.");
        RuleFor(r => r.Value).NotEmpty().WithMessage("value is required.");
    }
}
