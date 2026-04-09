using Baseball.Contracts.Stadium.V1;
using FluentValidation;
using StadiumService.Presentation.Extensions;

namespace StadiumService.Presentation.GRPC.Stadium.Validators;

public class GetStadiumAttributesOnRequestValidator : AbstractValidator<GetStadiumAttributesOnRequest>
{
    public GetStadiumAttributesOnRequestValidator()
    {
        RuleFor(r => r.StadiumId)
            .NotEmpty().WithMessage("stadium_id is required.")
            .Must(id => Guid.TryParse(id, out _)).WithMessage("stadium_id must be a valid GUID.");

        RuleFor(r => r.Date)
            .Must(d => !d.IsUnset()).WithMessage("date is required.")
            .Must(d => d.IsValidCalendarDate()).WithMessage("date must be a valid calendar date.");
    }
}
