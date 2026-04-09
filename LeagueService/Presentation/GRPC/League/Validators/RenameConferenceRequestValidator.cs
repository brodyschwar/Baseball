using Baseball.Contracts.League.V1;
using FluentValidation;

namespace LeagueService.Presentation.GRPC.League.Validators;

public class RenameConferenceRequestValidator : AbstractValidator<RenameConferenceRequest>
{
    public RenameConferenceRequestValidator()
    {
        RuleFor(r => r.LeagueId).NotEmpty().WithMessage("league_id is required.");
        RuleFor(r => r.ConferenceId).NotEmpty().WithMessage("conference_id is required.");
        RuleFor(r => r.NewName).NotEmpty().WithMessage("new_name is required.");
    }
}
