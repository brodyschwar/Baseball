using Baseball.Contracts.Stadium.V1;
using FluentValidation;

namespace StadiumService.Presentation.GRPC.Stadium.Validators;

public class UpdateStadiumAttributesRequestValidator : AbstractValidator<UpdateStadiumAttributesRequest>
{
    public UpdateStadiumAttributesRequestValidator()
    {
        RuleFor(r => r.StadiumId)
            .NotEmpty().WithMessage("stadium_id is required.")
            .Must(id => Guid.TryParse(id, out _)).WithMessage("stadium_id must be a valid GUID.");

        RuleFor(r => r.Name)
            .Must(n => n is null || !string.IsNullOrWhiteSpace(n))
            .WithMessage("name must not be empty when provided.");

        RuleFor(r => r.Name)
            .Must(n => n is null || n.Length <= 200)
            .WithMessage("name must be 200 characters or fewer.");

        RuleFor(r => r.Capacity)
            .Must(c => c is null || c.Value > 0)
            .WithMessage("capacity must be a positive integer when provided.");

        When(r => r.Dimensions is not null, () =>
        {
            RuleFor(r => r.Dimensions.LeftField).GreaterThan(0).WithMessage("dimensions.left_field must be positive.");
            RuleFor(r => r.Dimensions.Center).GreaterThan(0).WithMessage("dimensions.center must be positive.");
            RuleFor(r => r.Dimensions.RightField).GreaterThan(0).WithMessage("dimensions.right_field must be positive.");
            RuleFor(r => r.Dimensions.LeftCenter)
                .GreaterThan(0).WithMessage("dimensions.left_center must be positive when provided.")
                .When(r => r.Dimensions.LeftCenter != 0);
            RuleFor(r => r.Dimensions.RightCenter)
                .GreaterThan(0).WithMessage("dimensions.right_center must be positive when provided.")
                .When(r => r.Dimensions.RightCenter != 0);
        });
    }
}
