using Baseball.Contracts.Stadium.V1;
using FluentValidation;
using StadiumService.Presentation.Extensions;

namespace StadiumService.Presentation.GRPC.Stadium.Validators;

public class RecordStadiumAttributeChangeRequestValidator : AbstractValidator<RecordStadiumAttributeChangeRequest>
{
    public RecordStadiumAttributeChangeRequestValidator()
    {
        RuleFor(r => r.StadiumId)
            .NotEmpty().WithMessage("stadium_id is required.")
            .Must(id => Guid.TryParse(id, out _)).WithMessage("stadium_id must be a valid GUID.");

        RuleFor(r => r.EffectiveFrom)
            .Must(d => !d.IsUnset()).WithMessage("effective_from is required.")
            .Must(d => d.IsValidCalendarDate()).WithMessage("effective_from must be a valid calendar date.");

        RuleFor(r => r.PlayingSurface)
            .NotEqual(PlayingSurfaceType.Unspecified).WithMessage("playing_surface must be specified.");

        RuleFor(r => r.Type)
            .NotEqual(StadiumType.Unspecified).WithMessage("type must be specified.");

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
    }
}
