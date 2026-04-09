using Baseball.Contracts.League.V1;
using FluentValidation;
using LeagueService.Presentation.Extensions;

namespace LeagueService.Presentation.GRPC.League.Validators;

public class DeactivateLeagueStructureRequestValidator : AbstractValidator<DeactivateLeagueStructureRequest>
{
    public DeactivateLeagueStructureRequestValidator()
    {
        RuleFor(r => r.LeagueId).NotEmpty().WithMessage("league_id is required.");
        RuleFor(r => r.StructureId).NotEmpty().WithMessage("structure_id is required.");
        RuleFor(r => r.EffectiveTo)
            .Must(d => !d.IsUnset()).WithMessage("effective_to is required.");
    }
}
