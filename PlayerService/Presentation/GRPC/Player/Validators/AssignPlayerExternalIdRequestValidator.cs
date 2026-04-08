using Baseball.Contracts.Player.V1;
using FluentValidation;

namespace PlayerService.Presentation.GRPC.Player.Validators;

public class AssignPlayerExternalIdRequestValidator : AbstractValidator<AssignPlayerExternalIdRequest>
{
    public AssignPlayerExternalIdRequestValidator()
    {
        RuleFor(r => r.PlayerId).NotEmpty();
        RuleFor(r => r.ExternalId).NotNull();
        When(r => r.ExternalId is not null, () =>
        {
            RuleFor(r => r.ExternalId.Source)
                .NotEqual(PlayerExternalIdSource.Unspecified)
                .WithMessage("external_id.source must be specified.");
            RuleFor(r => r.ExternalId.Value).NotEmpty();
        });
    }
}
