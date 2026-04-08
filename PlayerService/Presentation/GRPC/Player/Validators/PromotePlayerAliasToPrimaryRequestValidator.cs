using Baseball.Contracts.Player.V1;
using FluentValidation;

namespace PlayerService.Presentation.GRPC.Player.Validators;

public class PromotePlayerAliasToPrimaryRequestValidator : AbstractValidator<PromotePlayerAliasToPrimaryRequest>
{
    public PromotePlayerAliasToPrimaryRequestValidator()
    {
        RuleFor(r => r.PlayerId).NotEmpty();
        RuleFor(r => r.AliasId).NotEmpty();
    }
}
