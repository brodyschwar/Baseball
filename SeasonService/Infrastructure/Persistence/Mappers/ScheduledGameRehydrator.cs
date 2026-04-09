using ErrorOr;
using SeasonService.Domain.Enums;
using SeasonService.Domain.ValueObjects;
using SeasonService.Infrastructure.Abstractions.Mapping;
using SeasonService.Infrastructure.Persistence.PersistenceModels;
using DomainGame = SeasonService.Domain.ScheduledGame.ScheduledGame;

namespace SeasonService.Infrastructure.Persistence.Mappers;

/// <summary>
/// Reconstructs the <see cref="DomainGame"/> aggregate from its persisted form via
/// <see cref="DomainGame.Rehydrate"/>. Does not raise any domain events.
/// </summary>
public sealed class ScheduledGameRehydrator : IRehydrator<ScheduledGamePersistenceModel, DomainGame>
{
    public ErrorOr<DomainGame> Rehydrate(ScheduledGamePersistenceModel model)
    {
        var id         = ScheduledGameId.From(model.Id);
        var leagueId   = LeagueId.From(model.LeagueId);
        var seasonId   = new SeasonId(leagueId, model.Year);
        var homeTeamId = TeamId.From(model.HomeTeamId);
        var awayTeamId = TeamId.From(model.AwayTeamId);
        var stadiumId  = StadiumId.From(model.StadiumId);
        var gameType   = (GameType)model.GameType;
        var status     = (GameStatus)model.Status;

        return DomainGame.Rehydrate(id, seasonId, homeTeamId, awayTeamId,
            stadiumId, model.ScheduledAt, gameType, status);
    }
}
