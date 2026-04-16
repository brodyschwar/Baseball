using Baseball.Contracts.Player.V1;
using FluentValidation;
using PlayerService.Presentation.Extensions;

namespace PlayerService.Presentation.GRPC.Player.Validators;

public class InsertPlayerStatusPeriodRequestValidator : AbstractValidator<InsertPlayerStatusPeriodRequest>
{
    public InsertPlayerStatusPeriodRequestValidator()
    {
        RuleFor(r => r.PlayerId).NotEmpty();
        RuleFor(r => r.Status)
            .NotEqual(PlayerStatus.Unspecified).WithMessage("status must be specified.");
        RuleFor(r => r.EffectiveFrom)
            .Must(d => !d.IsUnset()).WithMessage("effective_from is required.");
    }
}
