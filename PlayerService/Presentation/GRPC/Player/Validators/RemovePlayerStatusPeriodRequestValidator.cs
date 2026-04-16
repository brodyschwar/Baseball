using Baseball.Contracts.Player.V1;
using FluentValidation;

namespace PlayerService.Presentation.GRPC.Player.Validators;

public class RemovePlayerStatusPeriodRequestValidator : AbstractValidator<RemovePlayerStatusPeriodRequest>
{
    public RemovePlayerStatusPeriodRequestValidator()
    {
        RuleFor(r => r.PlayerId).NotEmpty();
        RuleFor(r => r.PeriodId).NotEmpty();
    }
}
