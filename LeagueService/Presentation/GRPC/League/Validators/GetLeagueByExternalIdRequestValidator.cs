using Baseball.Contracts.League.V1;
using FluentValidation;

namespace LeagueService.Presentation.GRPC.League.Validators;

public class GetLeagueByExternalIdRequestValidator : AbstractValidator<GetLeagueByExternalIdRequest>
{
    public GetLeagueByExternalIdRequestValidator()
    {
        RuleFor(r => r.Source)
            .NotEqual(LeagueExternalIdSource.Unspecified)
            .WithMessage("source must be specified.");
        RuleFor(r => r.Value).NotEmpty().WithMessage("value is required.");
    }
}
