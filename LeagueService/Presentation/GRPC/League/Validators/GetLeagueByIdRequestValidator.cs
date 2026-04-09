using Baseball.Contracts.League.V1;
using FluentValidation;

namespace LeagueService.Presentation.GRPC.League.Validators;

public class GetLeagueByIdRequestValidator : AbstractValidator<GetLeagueByIdRequest>
{
    public GetLeagueByIdRequestValidator()
    {
        RuleFor(r => r.LeagueId).NotEmpty().WithMessage("league_id is required.");
    }
}
