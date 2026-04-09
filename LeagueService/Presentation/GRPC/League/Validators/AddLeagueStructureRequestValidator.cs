using Baseball.Contracts.League.V1;
using FluentValidation;
using LeagueService.Presentation.Extensions;

namespace LeagueService.Presentation.GRPC.League.Validators;

public class AddLeagueStructureRequestValidator : AbstractValidator<AddLeagueStructureRequest>
{
    public AddLeagueStructureRequestValidator()
    {
        RuleFor(r => r.LeagueId).NotEmpty().WithMessage("league_id is required.");
        RuleFor(r => r.EffectiveFrom)
            .Must(d => !d.IsUnset()).WithMessage("effective_from is required.");
    }
}
