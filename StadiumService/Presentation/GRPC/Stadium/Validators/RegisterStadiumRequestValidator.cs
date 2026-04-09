using Baseball.Contracts.Stadium.V1;
using FluentValidation;
using StadiumService.Presentation.Extensions;

namespace StadiumService.Presentation.GRPC.Stadium.Validators;

public class RegisterStadiumRequestValidator : AbstractValidator<RegisterStadiumRequest>
{
    public RegisterStadiumRequestValidator()
    {
        RuleFor(r => r.Name).NotEmpty().WithMessage("name is required.");
        RuleFor(r => r.Name).MaximumLength(200).WithMessage("name must be 200 characters or fewer.");

        RuleFor(r => r.Location).NotNull().WithMessage("location is required.");
        When(r => r.Location is not null, () =>
        {
            RuleFor(r => r.Location.City).NotEmpty().WithMessage("location.city is required.");
            RuleFor(r => r.Location.Country).NotEmpty().WithMessage("location.country is required.");
        });

        RuleFor(r => r.OpenedOn)
            .Must(d => !d.IsUnset()).WithMessage("opened_on is required.")
            .Must(d => d.IsValidCalendarDate()).WithMessage("opened_on must be a valid calendar date.");

        RuleFor(r => r.Type)
            .NotEqual(StadiumType.Unspecified).WithMessage("type must be specified.");

        RuleFor(r => r.Orientation)
            .NotEqual(StadiumOrientation.Unspecified).WithMessage("orientation must be specified.");

        RuleFor(r => r.PlayingSurface)
            .NotEqual(PlayingSurfaceType.Unspecified).WithMessage("playing_surface must be specified.");

        RuleFor(r => r.Elevation)
            .InclusiveBetween(-1400, 15000)
            .WithMessage("elevation must be between -1400 and 15000 feet.");

        RuleFor(r => r.Capacity)
            .Must(c => c is null || c.Value > 0)
            .WithMessage("capacity must be a positive integer.");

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

        RuleForEach(r => r.InitialExternalIds).ChildRules(child =>
        {
            child.RuleFor(e => e.Source)
                 .NotEqual(StadiumExternalIdSource.Unspecified)
                 .WithMessage("external id source must be specified.");
            child.RuleFor(e => e.Value).NotEmpty().WithMessage("external id value must not be empty.");
        });
    }
}
