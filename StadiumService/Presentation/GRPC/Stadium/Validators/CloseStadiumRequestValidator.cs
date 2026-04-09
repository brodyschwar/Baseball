using Baseball.Contracts.Stadium.V1;
using FluentValidation;
using StadiumService.Presentation.Extensions;

namespace StadiumService.Presentation.GRPC.Stadium.Validators;

public class CloseStadiumRequestValidator : AbstractValidator<CloseStadiumRequest>
{
    public CloseStadiumRequestValidator()
    {
        RuleFor(r => r.StadiumId)
            .NotEmpty().WithMessage("stadium_id is required.")
            .Must(id => Guid.TryParse(id, out _)).WithMessage("stadium_id must be a valid GUID.");

        RuleFor(r => r.ClosedOn)
            .Must(d => !d.IsUnset()).WithMessage("closed_on is required.")
            .Must(d => d.IsValidCalendarDate()).WithMessage("closed_on must be a valid calendar date.");
    }
}
