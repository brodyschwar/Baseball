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

        RuleFor(r => r)
            .Must(r => r.Name is not null)
            .WithMessage("at least one attribute must be provided.")
            .OverridePropertyName("request");

        RuleFor(r => r.Name)
            .Must(n => n is null || !string.IsNullOrWhiteSpace(n))
            .WithMessage("name must not be empty when provided.");

        RuleFor(r => r.Name)
            .Must(n => n is null || n.Length <= 200)
            .WithMessage("name must be 200 characters or fewer.");
    }
}
