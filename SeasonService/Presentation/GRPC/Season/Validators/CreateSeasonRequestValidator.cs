using Baseball.Contracts.Season.V1;
using FluentValidation;
using DomainSeason = SeasonService.Domain.Season.Season;

namespace SeasonService.Presentation.GRPC.Season.Validators;

public class CreateSeasonRequestValidator : AbstractValidator<CreateSeasonRequest>
{
    public CreateSeasonRequestValidator()
    {
        RuleFor(r => r.LeagueId)
            .NotEmpty().WithMessage("league_id is required.")
            .Must(id => Guid.TryParse(id, out _)).WithMessage("league_id must be a valid GUID.");

        RuleFor(r => r.Year)
            .GreaterThanOrEqualTo(DomainSeason.MinYear)
            .WithMessage($"year must be >= {DomainSeason.MinYear}.")
            .LessThanOrEqualTo(DateTime.UtcNow.Year + 5)
            .WithMessage("year must not be more than 5 years in the future.");
    }
}
