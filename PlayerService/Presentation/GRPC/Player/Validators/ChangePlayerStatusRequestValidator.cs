using Baseball.Contracts.Player.V1;
using FluentValidation;
using PlayerService.Presentation.Extensions;

namespace PlayerService.Presentation.GRPC.Player.Validators;

public class ChangePlayerStatusRequestValidator : AbstractValidator<ChangePlayerStatusRequest>
{
    public ChangePlayerStatusRequestValidator()
    {
        RuleFor(r => r.PlayerId).NotEmpty();
        RuleFor(r => r.NewStatus)
            .NotEqual(PlayerStatus.Unspecified).WithMessage("new_status must be specified.");
        RuleFor(r => r.EffectiveFrom)
            .Must(d => !d.IsUnset()).WithMessage("effective_from is required.");
    }
}
