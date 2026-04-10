using ErrorOr;
using SeasonService.Application.Abstractions.Messaging;
using SeasonService.Application.Abstractions.Repositories;
using SeasonService.Application.Queries;
using SeasonService.Domain.ValueObjects;
using DomainGame = SeasonService.Domain.ScheduledGame.ScheduledGame;

namespace SeasonService.Application.ScheduledGame.ScheduleGame;

public class ScheduleGameCommandHandler(
    IRepository<DomainGame, ScheduledGameId> _gameRepo,
    IUnitOfWork _unitOfWork,
    IQueryHandler<DoesSeasonContainTeamQuery, bool> _containsTeam,
    IQueryHandler<WasStadiumActiveOnQuery, bool> _stadiumActiveOn,
    TimeProvider _timeProvider)
    : ICommandHandler<ScheduleGameCommand, ScheduledGameId>
{
    public async Task<ErrorOr<ScheduledGameId>> HandleAsync(
        ScheduleGameCommand command, CancellationToken cancellationToken = default)
    {
        var seasonId = new SeasonId(command.LeagueId, command.Year);

        // 1. Verify both teams are enrolled in the season.
        var homeCheck = await _containsTeam.HandleAsync(
            new DoesSeasonContainTeamQuery(seasonId, command.HomeTeamId), cancellationToken);
        if (homeCheck.IsError) return homeCheck.Errors;
        if (!homeCheck.Value)
            return Error.Validation("ScheduleGame.HomeTeamNotInSeason",
                $"Home team {command.HomeTeamId.Value} is not enrolled in this season.");

        var awayCheck = await _containsTeam.HandleAsync(
            new DoesSeasonContainTeamQuery(seasonId, command.AwayTeamId), cancellationToken);
        if (awayCheck.IsError) return awayCheck.Errors;
        if (!awayCheck.Value)
            return Error.Validation("ScheduleGame.AwayTeamNotInSeason",
                $"Away team {command.AwayTeamId.Value} is not enrolled in this season.");

        // 2. Verify the stadium was active on the scheduled date.
        var gameDate = DateOnly.FromDateTime(command.ScheduledAt.UtcDateTime);
        var stadiumCheck = await _stadiumActiveOn.HandleAsync(
            new WasStadiumActiveOnQuery(command.StadiumId, gameDate), cancellationToken);
        if (stadiumCheck.IsError) return stadiumCheck.Errors;
        if (!stadiumCheck.Value)
            return Error.Validation("ScheduleGame.StadiumNotActive",
                $"Stadium {command.StadiumId.Value} was not active on {gameDate}.");

        // 3. Create the ScheduledGame aggregate.
        var scheduleResult = DomainGame.Schedule(
            seasonId, command.HomeTeamId, command.AwayTeamId,
            command.StadiumId, command.ScheduledAt, command.GameType,
            _timeProvider);
        if (scheduleResult.IsError) return scheduleResult.Errors;

        var game = scheduleResult.Value;
        var addResult = await _gameRepo.AddAsync(game, cancellationToken);
        if (addResult.IsError) return addResult.Errors;

        var commitResult = await _unitOfWork.CommitAsync(cancellationToken);
        if (commitResult.IsError) return commitResult.Errors;

        return game.Id;
    }
}
