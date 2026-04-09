using Baseball.Contracts.League.V1;
using FluentValidation;

namespace LeagueService.Presentation.GRPC.League.Validators;

public class AssignLeagueExternalIdRequestValidator : AbstractValidator<AssignLeagueExternalIdRequest>
{
    public AssignLeagueExternalIdRequestValidator()
    {
        RuleFor(r => r.LeagueId).NotEmpty().WithMessage("league_id is required.");
        RuleFor(r => r.Source)
            .NotEqual(LeagueExternalIdSource.Unspecified)
            .WithMessage("source must be specified.");
        RuleFor(r => r.Value).NotEmpty().WithMessage("value is required.");
    }
}
