using Baseball.Contracts.League.V1;
using FluentValidation;

namespace LeagueService.Presentation.GRPC.League.Validators;

public class RemoveLeagueExternalIdRequestValidator : AbstractValidator<RemoveLeagueExternalIdRequest>
{
    public RemoveLeagueExternalIdRequestValidator()
    {
        RuleFor(r => r.LeagueId).NotEmpty().WithMessage("league_id is required.");
        RuleFor(r => r.Source)
            .NotEqual(LeagueExternalIdSource.Unspecified)
            .WithMessage("source must be specified.");
    }
}
