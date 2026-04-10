using ErrorOr;
using SeasonService.Application.Abstractions.Messaging;
using SeasonService.Application.Abstractions.Repositories;
using SeasonService.Application.Queries;
using SeasonService.Domain.ValueObjects;
using DomainSeason = SeasonService.Domain.Season.Season;

namespace SeasonService.Application.Season.RemoveTeamFromSeason;

public class RemoveTeamFromSeasonCommandHandler(
    IRepository<DomainSeason, SeasonId> _seasonRepo,
    IUnitOfWork _unitOfWork,
    IQueryHandler<AnyGamesForTeamInSeasonQuery, bool> _anyGames)
    : ICommandHandler<RemoveTeamFromSeasonCommand>
{
    public async Task<ErrorOr<Success>> HandleAsync(
        RemoveTeamFromSeasonCommand command, CancellationToken cancellationToken = default)
    {
        var seasonId = new SeasonId(command.LeagueId, command.Year);

        // 1. Guard: reject if non-cancelled games remain for this team.
        var gamesExist = await _anyGames.HandleAsync(
            new AnyGamesForTeamInSeasonQuery(command.TeamId, seasonId), cancellationToken);
        if (gamesExist.IsError) return gamesExist.Errors;
        if (gamesExist.Value)
            return Error.Conflict("RemoveTeamFromSeason.GamesExist",
                $"Team {command.TeamId.Value} has scheduled games in this season. " +
                "Cancel all games before removing the team.");

        // 2. Load season and remove the team.
        var seasonResult = await _seasonRepo.GetByIdAsync(seasonId, cancellationToken);
        if (seasonResult.IsError) return seasonResult.Errors;

        var removeResult = seasonResult.Value.RemoveTeam(command.TeamId);
        if (removeResult.IsError) return removeResult.Errors;

        return await _unitOfWork.CommitAsync(cancellationToken);
    }
}
