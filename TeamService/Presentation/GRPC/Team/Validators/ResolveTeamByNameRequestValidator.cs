using Baseball.Contracts.Team.V1;
using FluentValidation;

namespace TeamService.Presentation.GRPC.Team.Validators;

public class ResolveTeamByNameRequestValidator : AbstractValidator<ResolveTeamByNameRequest>
{
    public ResolveTeamByNameRequestValidator()
    {
        RuleFor(r => r.Name).NotEmpty().WithMessage("name is required.");
        RuleFor(r => r.Limit).InclusiveBetween(0, 100).WithMessage("limit must be between 0 and 100.");
    }
}
