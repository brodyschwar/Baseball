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

        RuleFor(r => r.Orientation)
            .NotEqual(StadiumOrientation.Unspecified).WithMessage("orientation must be specified.");

        RuleFor(r => r.Elevation)
            .InclusiveBetween(-1400, 15000)
            .WithMessage("elevation must be between -1400 and 15000 feet.");

        RuleFor(r => r.AttributePeriods)
            .NotEmpty().WithMessage("attribute_periods must contain at least one entry.");

        RuleForEach(r => r.AttributePeriods).ChildRules(period =>
        {
            period.RuleFor(p => p.EffectiveFrom)
                .Must(d => !d.IsUnset()).WithMessage("effective_from is required.")
                .Must(d => d.IsValidCalendarDate()).WithMessage("effective_from must be a valid calendar date.");
            period.RuleFor(p => p.PlayingSurface)
                .NotEqual(PlayingSurfaceType.Unspecified).WithMessage("playing_surface must be specified.");
            period.RuleFor(p => p.Type)
                .NotEqual(StadiumType.Unspecified).WithMessage("type must be specified.");
            period.RuleFor(p => p.Capacity)
                .Must(c => c is null || c.Value > 0)
                .WithMessage("capacity must be a positive integer.");
            period.When(p => p.Dimensions is not null, () =>
            {
                period.RuleFor(p => p.Dimensions.LeftField).GreaterThan(0)
                    .WithMessage("dimensions.left_field must be positive.");
                period.RuleFor(p => p.Dimensions.Center).GreaterThan(0)
                    .WithMessage("dimensions.center must be positive.");
                period.RuleFor(p => p.Dimensions.RightField).GreaterThan(0)
                    .WithMessage("dimensions.right_field must be positive.");
                period.RuleFor(p => p.Dimensions.LeftCenter)
                    .GreaterThan(0).WithMessage("dimensions.left_center must be positive when provided.")
                    .When(p => p.Dimensions.LeftCenter != 0);
                period.RuleFor(p => p.Dimensions.RightCenter)
                    .GreaterThan(0).WithMessage("dimensions.right_center must be positive when provided.")
                    .When(p => p.Dimensions.RightCenter != 0);
            });
        });

        // Cross-field: first period effective_from must equal opened_on.
        RuleFor(r => r)
            .Must(r => r.AttributePeriods.Count == 0
                       || r.OpenedOn.IsUnset()
                       || !r.OpenedOn.IsValidCalendarDate()
                       || r.AttributePeriods[0].EffectiveFrom.IsUnset()
                       || !r.AttributePeriods[0].EffectiveFrom.IsValidCalendarDate()
                       || r.AttributePeriods[0].EffectiveFrom.ToDateOnly() == r.OpenedOn.ToDateOnly())
            .WithMessage("attribute_periods[0].effective_from must equal opened_on.")
            .When(r => r.AttributePeriods.Count > 0);

        // Cross-field: periods strictly ascending.
        RuleFor(r => r.AttributePeriods)
            .Must(periods =>
            {
                for (var i = 1; i < periods.Count; i++)
                {
                    if (periods[i].EffectiveFrom.IsUnset() || periods[i - 1].EffectiveFrom.IsUnset())
                        continue;
                    if (!periods[i].EffectiveFrom.IsValidCalendarDate() || !periods[i - 1].EffectiveFrom.IsValidCalendarDate())
                        continue;
                    if (periods[i].EffectiveFrom.ToDateOnly() <= periods[i - 1].EffectiveFrom.ToDateOnly())
                        return false;
                }
                return true;
            })
            .WithMessage("attribute_periods must be ordered by effective_from ascending with no duplicate dates.")
            .When(r => r.AttributePeriods.Count > 1);

        RuleForEach(r => r.InitialExternalIds).ChildRules(child =>
        {
            child.RuleFor(e => e.Source)
                 .NotEqual(StadiumExternalIdSource.Unspecified)
                 .WithMessage("external id source must be specified.");
            child.RuleFor(e => e.Value).NotEmpty().WithMessage("external id value must not be empty.");
        });
    }
}
