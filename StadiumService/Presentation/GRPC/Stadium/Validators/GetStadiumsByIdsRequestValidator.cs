using Baseball.Contracts.Stadium.V1;
using FluentValidation;

namespace StadiumService.Presentation.GRPC.Stadium.Validators;

public class GetStadiumsByIdsRequestValidator : AbstractValidator<GetStadiumsByIdsRequest>
{
    public GetStadiumsByIdsRequestValidator()
    {
        RuleFor(r => r.StadiumIds).NotEmpty().WithMessage("stadium_ids must not be empty.");
        RuleForEach(r => r.StadiumIds)
            .Must(id => Guid.TryParse(id, out _)).WithMessage("each stadium_id must be a valid GUID.");
    }
}
