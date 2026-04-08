using Baseball.Contracts.Player.V1;
using FluentValidation;

namespace PlayerService.Presentation.GRPC.Player.Validators;

public class RemovePlayerAliasRequestValidator : AbstractValidator<RemovePlayerAliasRequest>
{
    public RemovePlayerAliasRequestValidator()
    {
        RuleFor(r => r.PlayerId).NotEmpty();
        RuleFor(r => r.AliasId).NotEmpty();
    }
}
