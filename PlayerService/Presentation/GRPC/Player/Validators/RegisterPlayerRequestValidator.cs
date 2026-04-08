using Baseball.Contracts.Player.V1;
using FluentValidation;
using PlayerService.Presentation.Extensions;

namespace PlayerService.Presentation.GRPC.Player.Validators;

public class RegisterPlayerRequestValidator : AbstractValidator<RegisterPlayerRequest>
{
    public RegisterPlayerRequestValidator()
    {
        RuleFor(r => r.FullName).NotNull().WithMessage("full_name is required.");
        When(r => r.FullName is not null, () =>
        {
            RuleFor(r => r.FullName.First).NotEmpty().WithMessage("full_name.first is required.");
            RuleFor(r => r.FullName.Last).NotEmpty().WithMessage("full_name.last is required.");
        });

        RuleFor(r => r.DateOfBirth)
            .Must(d => !d.IsUnset()).WithMessage("date_of_birth is required.")
            .Must(d => d.IsUnset() || d.ToDateOnly() < DateOnly.FromDateTime(DateTime.UtcNow))
            .WithMessage("date_of_birth must be in the past.");

        // debut_date, when set, must be on or after date_of_birth — defense-in-depth
        // for the same rule the aggregate enforces.
        RuleFor(r => r)
            .Must(r => r.DebutDate.IsUnset()
                       || r.DateOfBirth.IsUnset()
                       || r.DebutDate.ToDateOnly() >= r.DateOfBirth.ToDateOnly())
            .WithMessage("debut_date cannot be before date_of_birth.")
            .WithName("debut_date");

        RuleFor(r => r.BirthCity).NotNull().WithMessage("birth_city is required.");
        When(r => r.BirthCity is not null, () =>
        {
            RuleFor(r => r.BirthCity.City).NotEmpty().WithMessage("birth_city.city is required.");
            RuleFor(r => r.BirthCity.Country).NotEmpty().WithMessage("birth_city.country is required.");
        });

        RuleFor(r => r.BattingHandedness)
            .NotEqual(BattingHandedness.Unspecified).WithMessage("batting_handedness must be specified.");
        RuleFor(r => r.ThrowingHandedness)
            .NotEqual(ThrowingHandedness.Unspecified).WithMessage("throwing_handedness must be specified.");

        RuleFor(r => r.HeightInches)
            .InclusiveBetween(0, 120).WithMessage("height_inches must be between 0 and 120 (0 = unset).");

        RuleForEach(r => r.InitialExternalIds).ChildRules(child =>
        {
            child.RuleFor(e => e.Source)
                 .NotEqual(PlayerExternalIdSource.Unspecified)
                 .WithMessage("external id source must be specified.");
            child.RuleFor(e => e.Value).NotEmpty().WithMessage("external id value must not be empty.");
        });
    }
}
