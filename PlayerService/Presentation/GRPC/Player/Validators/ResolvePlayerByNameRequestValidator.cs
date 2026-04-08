using Baseball.Contracts.Player.V1;
using FluentValidation;

namespace PlayerService.Presentation.GRPC.Player.Validators;

public class ResolvePlayerByNameRequestValidator : AbstractValidator<ResolvePlayerByNameRequest>
{
    public ResolvePlayerByNameRequestValidator()
    {
        RuleFor(r => r.Name).NotEmpty().WithMessage("name is required.");
        RuleFor(r => r.Limit).InclusiveBetween(0, 100).WithMessage("limit must be between 0 and 100.");
    }
}
