using Baseball.Contracts.Season.V1;
using FluentValidation;

namespace SeasonService.Presentation.GRPC.Season.Validators;

public class GetSeasonRequestValidator : AbstractValidator<GetSeasonRequest>
{
    public GetSeasonRequestValidator()
    {
        RuleFor(r => r.LeagueId)
            .NotEmpty().WithMessage("league_id is required.")
            .Must(id => Guid.TryParse(id, out _)).WithMessage("league_id must be a valid GUID.");

        RuleFor(r => r.Year).GreaterThan(0).WithMessage("year is required.");
    }
}
