using Baseball.Contracts.Stadium.V1;
using FluentValidation;

namespace StadiumService.Presentation.GRPC.Stadium.Validators;

public class GetStadiumByExternalIdRequestValidator : AbstractValidator<GetStadiumByExternalIdRequest>
{
    public GetStadiumByExternalIdRequestValidator()
    {
        RuleFor(r => r.Source)
            .NotEqual(StadiumExternalIdSource.Unspecified).WithMessage("source must be specified.");

        RuleFor(r => r.Value).NotEmpty().WithMessage("value must not be empty.");
    }
}
