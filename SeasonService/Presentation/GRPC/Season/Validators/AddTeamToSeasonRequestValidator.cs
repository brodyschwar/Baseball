using Baseball.Contracts.Season.V1;
using FluentValidation;

namespace SeasonService.Presentation.GRPC.Season.Validators;

public class AddTeamToSeasonRequestValidator : AbstractValidator<AddTeamToSeasonRequest>
{
    public AddTeamToSeasonRequestValidator()
    {
        RuleFor(r => r.LeagueId)
            .NotEmpty().WithMessage("league_id is required.")
            .Must(id => Guid.TryParse(id, out _)).WithMessage("league_id must be a valid GUID.");

        RuleFor(r => r.Year).GreaterThan(0).WithMessage("year is required.");

        RuleFor(r => r.TeamId)
            .NotEmpty().WithMessage("team_id is required.")
            .Must(id => Guid.TryParse(id, out _)).WithMessage("team_id must be a valid GUID.");

        RuleFor(r => r.DivisionId)
            .NotEmpty().WithMessage("division_id is required.")
            .Must(id => Guid.TryParse(id, out _)).WithMessage("division_id must be a valid GUID.");
    }
}
