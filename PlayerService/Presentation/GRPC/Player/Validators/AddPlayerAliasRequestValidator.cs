using Baseball.Contracts.Player.V1;
using FluentValidation;

namespace PlayerService.Presentation.GRPC.Player.Validators;

public class AddPlayerAliasRequestValidator : AbstractValidator<AddPlayerAliasRequest>
{
    public AddPlayerAliasRequestValidator()
    {
        RuleFor(r => r.PlayerId).NotEmpty();
        RuleFor(r => r.Value).NotEmpty().WithMessage("value is required.");
    }
}
