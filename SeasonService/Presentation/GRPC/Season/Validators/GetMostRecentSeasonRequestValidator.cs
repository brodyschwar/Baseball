using Baseball.Contracts.Season.V1;
using FluentValidation;

namespace SeasonService.Presentation.GRPC.Season.Validators;

public class GetMostRecentSeasonRequestValidator : AbstractValidator<GetMostRecentSeasonRequest>
{
    public GetMostRecentSeasonRequestValidator()
    {
        RuleFor(r => r.LeagueId)
            .NotEmpty().WithMessage("league_id is required.")
            .Must(id => Guid.TryParse(id, out _)).WithMessage("league_id must be a valid GUID.");
    }
}
