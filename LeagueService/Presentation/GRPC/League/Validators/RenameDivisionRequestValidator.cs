using Baseball.Contracts.League.V1;
using FluentValidation;

namespace LeagueService.Presentation.GRPC.League.Validators;

public class RenameDivisionRequestValidator : AbstractValidator<RenameDivisionRequest>
{
    public RenameDivisionRequestValidator()
    {
        RuleFor(r => r.LeagueId).NotEmpty().WithMessage("league_id is required.");
        RuleFor(r => r.DivisionId).NotEmpty().WithMessage("division_id is required.");
        RuleFor(r => r.NewName).NotEmpty().WithMessage("new_name is required.");
    }
}
