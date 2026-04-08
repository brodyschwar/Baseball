using Baseball.Contracts.Player.V1;
using FluentValidation;
using PlayerService.Presentation.Extensions;

namespace PlayerService.Presentation.GRPC.Player.Validators;

public class WasPlayerActiveOnRequestValidator : AbstractValidator<WasPlayerActiveOnRequest>
{
    public WasPlayerActiveOnRequestValidator()
    {
        RuleFor(r => r.PlayerId)
            .NotEmpty().WithMessage("player_id is required.")
            .Must(id => Guid.TryParse(id, out _)).WithMessage("player_id must be a valid GUID.");
        RuleFor(r => r.Date)
            .Must(d => !d.IsUnset()).WithMessage("date is required.");
    }
}
