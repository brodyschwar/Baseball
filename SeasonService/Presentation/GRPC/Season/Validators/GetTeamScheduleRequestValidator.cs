using Baseball.Contracts.Season.V1;
using FluentValidation;

namespace SeasonService.Presentation.GRPC.Season.Validators;

public class GetTeamScheduleRequestValidator : AbstractValidator<GetTeamScheduleRequest>
{
    public GetTeamScheduleRequestValidator()
    {
        RuleFor(r => r.TeamId)
            .NotEmpty().WithMessage("team_id is required.")
            .Must(id => Guid.TryParse(id, out _)).WithMessage("team_id must be a valid GUID.");

        RuleFor(r => r.LeagueId)
            .NotEmpty().WithMessage("league_id is required.")
            .Must(id => Guid.TryParse(id, out _)).WithMessage("league_id must be a valid GUID.");

        RuleFor(r => r.Year).GreaterThan(0).WithMessage("year is required.");

        RuleFor(r => r.GameTypeFilter)
            .Must(gt => Enum.IsDefined(typeof(GameType), gt))
            .WithMessage("game_type_filter must be a known game type value.");
    }
}
