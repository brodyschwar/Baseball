using Baseball.Contracts.Season.V1;
using FluentValidation;

namespace SeasonService.Presentation.GRPC.Season.Validators;

public class GetGamesOnDateRequestValidator : AbstractValidator<GetGamesOnDateRequest>
{
    public GetGamesOnDateRequestValidator()
    {
        RuleFor(r => r.LeagueId)
            .NotEmpty().WithMessage("league_id is required.")
            .Must(id => Guid.TryParse(id, out _)).WithMessage("league_id must be a valid GUID.");

        RuleFor(r => r.Year).GreaterThan(0).WithMessage("year is required.");

        RuleFor(r => r.Date).NotNull().WithMessage("date is required.");
        When(r => r.Date is not null, () =>
        {
            RuleFor(r => r.Date)
                .Must(d =>
                {
                    try { _ = new DateOnly(d.Year, d.Month, d.Day); return true; }
                    catch { return false; }
                })
                .WithMessage("date must be a valid calendar date.");
        });
    }
}
