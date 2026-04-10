using Baseball.Contracts.Season.V1;
using FluentValidation;
using ProtoGameType = Baseball.Contracts.Season.V1.GameType;

namespace SeasonService.Presentation.GRPC.Season.Validators;

public class ScheduleGameRequestValidator : AbstractValidator<ScheduleGameRequest>
{
    public ScheduleGameRequestValidator()
    {
        RuleFor(r => r.LeagueId)
            .NotEmpty().WithMessage("league_id is required.")
            .Must(id => Guid.TryParse(id, out _)).WithMessage("league_id must be a valid GUID.");

        RuleFor(r => r.Year).GreaterThan(0).WithMessage("year is required.");

        RuleFor(r => r.HomeTeamId)
            .NotEmpty().WithMessage("home_team_id is required.")
            .Must(id => Guid.TryParse(id, out _)).WithMessage("home_team_id must be a valid GUID.");

        RuleFor(r => r.AwayTeamId)
            .NotEmpty().WithMessage("away_team_id is required.")
            .Must(id => Guid.TryParse(id, out _)).WithMessage("away_team_id must be a valid GUID.");

        RuleFor(r => r)
            .Must(r => r.HomeTeamId != r.AwayTeamId)
            .WithMessage("home_team_id and away_team_id must differ.")
            .WithName("away_team_id");

        RuleFor(r => r.StadiumId)
            .NotEmpty().WithMessage("stadium_id is required.")
            .Must(id => Guid.TryParse(id, out _)).WithMessage("stadium_id must be a valid GUID.");

        RuleFor(r => r.ScheduledAt).NotNull().WithMessage("scheduled_at is required.");

        RuleFor(r => r.GameType)
            .NotEqual(ProtoGameType.Unspecified).WithMessage("game_type must be specified.");
    }
}
