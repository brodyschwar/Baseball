using ErrorOr;
using SeasonService.Application.Abstractions.ExternalServices;
using SeasonService.Application.Abstractions.Messaging;
using SeasonService.Application.Abstractions.Repositories;
using SeasonService.Domain.ValueObjects;
using DomainGame = SeasonService.Domain.ScheduledGame.ScheduledGame;

namespace SeasonService.Application.ScheduledGame.ScheduleGame;

public class ScheduleGameCommandHandler(
    ISeasonRepository _seasonRepo,
    IScheduledGameRepository _gameRepo,
    IUnitOfWork _unitOfWork,
    IStadiumServiceClient _stadiumClient,
    TimeProvider _timeProvider)
    : ICommandHandler<ScheduleGameCommand, ScheduledGameId>
{
    public async Task<ErrorOr<ScheduledGameId>> HandleAsync(
        ScheduleGameCommand command, CancellationToken cancellationToken = default)
    {
        var seasonId = new SeasonId(command.LeagueId, command.Year);

        // 1. Load season and verify both teams are enrolled.
        var seasonResult = await _seasonRepo.GetByIdAsync(seasonId, cancellationToken);
        if (seasonResult.IsError) return seasonResult.Errors;

        var season = seasonResult.Value;
        if (!season.ContainsTeam(command.HomeTeamId))
            return Error.Validation("ScheduleGame.HomeTeamNotInSeason",
                $"Home team {command.HomeTeamId.Value} is not enrolled in this season.");
        if (!season.ContainsTeam(command.AwayTeamId))
            return Error.Validation("ScheduleGame.AwayTeamNotInSeason",
                $"Away team {command.AwayTeamId.Value} is not enrolled in this season.");

        // 2. Verify the stadium was active on the scheduled date.
        var gameDate = DateOnly.FromDateTime(command.ScheduledAt.UtcDateTime);
        var stadiumCheck = await _stadiumClient.WasStadiumActiveOnAsync(
            command.StadiumId, gameDate, cancellationToken);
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
