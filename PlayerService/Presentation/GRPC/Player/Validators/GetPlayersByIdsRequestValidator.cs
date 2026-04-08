using Baseball.Contracts.Player.V1;
using FluentValidation;

namespace PlayerService.Presentation.GRPC.Player.Validators;

public class GetPlayersByIdsRequestValidator : AbstractValidator<GetPlayersByIdsRequest>
{
    /// <summary>
    /// Caps the batch at 500 to keep response size bounded — downstream services
    /// hydrating large slates should page rather than send a single jumbo request.
    /// </summary>
    public const int MaxBatchSize = 500;

    public GetPlayersByIdsRequestValidator()
    {
        RuleFor(r => r.PlayerIds)
            .NotNull().WithMessage("player_ids is required.")
            .Must(ids => ids.Count > 0).WithMessage("player_ids must contain at least one id.")
            .Must(ids => ids.Count <= MaxBatchSize)
            .WithMessage($"player_ids must contain at most {MaxBatchSize} ids.");

        RuleForEach(r => r.PlayerIds)
            .Must(id => Guid.TryParse(id, out _))
            .WithMessage("each player_ids entry must be a valid GUID.");
    }
}
