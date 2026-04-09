using Baseball.Contracts.Stadium.V1;
using FluentValidation;

namespace StadiumService.Presentation.GRPC.Stadium.Validators;

public class RemoveStadiumExternalIdRequestValidator : AbstractValidator<RemoveStadiumExternalIdRequest>
{
    public RemoveStadiumExternalIdRequestValidator()
    {
        RuleFor(r => r.StadiumId)
            .NotEmpty().WithMessage("stadium_id is required.")
            .Must(id => Guid.TryParse(id, out _)).WithMessage("stadium_id must be a valid GUID.");

        RuleFor(r => r.Source)
            .NotEqual(StadiumExternalIdSource.Unspecified).WithMessage("source must be specified.");
    }
}
