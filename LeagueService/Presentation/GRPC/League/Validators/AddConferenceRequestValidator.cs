using Baseball.Contracts.League.V1;
using FluentValidation;

namespace LeagueService.Presentation.GRPC.League.Validators;

public class AddConferenceRequestValidator : AbstractValidator<AddConferenceRequest>
{
    public AddConferenceRequestValidator()
    {
        RuleFor(r => r.LeagueId).NotEmpty().WithMessage("league_id is required.");
        RuleFor(r => r.StructureId).NotEmpty().WithMessage("structure_id is required.");
        RuleFor(r => r.Name).NotEmpty().WithMessage("name is required.");
    }
}
