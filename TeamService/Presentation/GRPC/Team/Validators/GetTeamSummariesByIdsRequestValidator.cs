using Baseball.Contracts.Team.V1;
using FluentValidation;

namespace TeamService.Presentation.GRPC.Team.Validators;

public class GetTeamSummariesByIdsRequestValidator : AbstractValidator<GetTeamSummariesByIdsRequest>
{
    public GetTeamSummariesByIdsRequestValidator()
    {
        RuleFor(r => r.TeamIds).NotEmpty().WithMessage("team_ids must contain at least one id.");
        RuleForEach(r => r.TeamIds)
            .Must(id => Guid.TryParse(id, out _))
            .WithMessage("Each team_id must be a valid GUID.");
    }
}
