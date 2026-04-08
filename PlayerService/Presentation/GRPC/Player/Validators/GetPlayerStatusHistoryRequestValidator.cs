using Baseball.Contracts.Player.V1;
using FluentValidation;

namespace PlayerService.Presentation.GRPC.Player.Validators;

public class GetPlayerStatusHistoryRequestValidator : AbstractValidator<GetPlayerStatusHistoryRequest>
{
    public GetPlayerStatusHistoryRequestValidator()
    {
        RuleFor(r => r.PlayerId)
            .NotEmpty().WithMessage("player_id is required.")
            .Must(id => Guid.TryParse(id, out _)).WithMessage("player_id must be a valid GUID.");
    }
}
