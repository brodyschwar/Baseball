using Baseball.Contracts.League.V1;
using FluentValidation;
using LeagueService.Presentation.Extensions;

namespace LeagueService.Presentation.GRPC.League.Validators;

public class GetLeagueStructureOnRequestValidator : AbstractValidator<GetLeagueStructureOnRequest>
{
    public GetLeagueStructureOnRequestValidator()
    {
        RuleFor(r => r.LeagueId).NotEmpty().WithMessage("league_id is required.");
        RuleFor(r => r.Date).Must(d => !d.IsUnset()).WithMessage("date is required.");
    }
}
