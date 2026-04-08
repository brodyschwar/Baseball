using Baseball.Contracts.Player.V1;
using FluentValidation;

namespace PlayerService.Presentation.GRPC.Player.Validators;

public class RemovePlayerExternalIdRequestValidator : AbstractValidator<RemovePlayerExternalIdRequest>
{
    public RemovePlayerExternalIdRequestValidator()
    {
        RuleFor(r => r.PlayerId).NotEmpty();
        RuleFor(r => r.Source)
            .NotEqual(PlayerExternalIdSource.Unspecified)
            .WithMessage("source must be specified.");
    }
}
