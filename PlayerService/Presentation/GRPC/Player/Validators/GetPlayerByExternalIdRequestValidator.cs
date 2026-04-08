using Baseball.Contracts.Player.V1;
using FluentValidation;

namespace PlayerService.Presentation.GRPC.Player.Validators;

public class GetPlayerByExternalIdRequestValidator : AbstractValidator<GetPlayerByExternalIdRequest>
{
    public GetPlayerByExternalIdRequestValidator()
    {
        RuleFor(r => r.Source)
            .NotEqual(PlayerExternalIdSource.Unspecified)
            .WithMessage("source must be specified.");
        RuleFor(r => r.Value).NotEmpty().WithMessage("value is required.");
    }
}
