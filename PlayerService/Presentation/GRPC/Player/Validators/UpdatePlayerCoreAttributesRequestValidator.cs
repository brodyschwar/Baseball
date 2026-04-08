using Baseball.Contracts.Player.V1;
using FluentValidation;

namespace PlayerService.Presentation.GRPC.Player.Validators;

public class UpdatePlayerCoreAttributesRequestValidator : AbstractValidator<UpdatePlayerCoreAttributesRequest>
{
    public UpdatePlayerCoreAttributesRequestValidator()
    {
        RuleFor(r => r.PlayerId).NotEmpty().WithMessage("player_id is required.");
        RuleFor(r => r.HeightInches)
            .InclusiveBetween(0, 120).WithMessage("height_inches must be between 0 and 120 (0 = leave unchanged).");
    }
}
