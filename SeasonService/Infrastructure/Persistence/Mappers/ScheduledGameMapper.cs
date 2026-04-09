using ErrorOr;
using SeasonService.Infrastructure.Abstractions.Mapping;
using SeasonService.Infrastructure.Persistence.PersistenceModels;
using DomainGame = SeasonService.Domain.ScheduledGame.ScheduledGame;

namespace SeasonService.Infrastructure.Persistence.Mappers;

/// <summary>
/// Domain → persistence mapper for <see cref="DomainGame"/>. All properties are
/// scalar — no child collections to reconcile.
/// </summary>
public sealed class ScheduledGameMapper : IMapper<DomainGame, ScheduledGamePersistenceModel>
{
    public ErrorOr<Success> Map(DomainGame aggregate, ScheduledGamePersistenceModel model)
    {
        model.Id         = aggregate.Id.Value;
        model.LeagueId   = aggregate.SeasonId.LeagueId.Value;
        model.Year       = aggregate.SeasonId.Year;
        model.HomeTeamId = aggregate.HomeTeamId.Value;
        model.AwayTeamId = aggregate.AwayTeamId.Value;
        model.StadiumId  = aggregate.StadiumId.Value;
        model.ScheduledAt = aggregate.ScheduledAt;
        model.GameType   = (int)aggregate.GameType;
        model.Status     = (int)aggregate.Status;

        return Result.Success;
    }
}
