using Baseball.Contracts.Season.V1;
using FluentValidation;

namespace SeasonService.Presentation.GRPC.Season.Validators;

public class CancelGameRequestValidator : AbstractValidator<CancelGameRequest>
{
    public CancelGameRequestValidator()
    {
        RuleFor(r => r.ScheduledGameId)
            .NotEmpty().WithMessage("scheduled_game_id is required.")
            .Must(id => Guid.TryParse(id, out _)).WithMessage("scheduled_game_id must be a valid GUID.");
    }
}
