using ErrorOr;
using SeasonService.Application.Abstractions.Messaging;
using SeasonService.Application.Abstractions.Repositories;
using SeasonService.Application.Queries;
using SeasonService.Domain.ValueObjects;
using DomainSeason = SeasonService.Domain.Season.Season;

namespace SeasonService.Application.Season.AddTeamToSeason;

public class AddTeamToSeasonCommandHandler(
    IRepository<DomainSeason, SeasonId> _seasonRepo,
    IUnitOfWork _unitOfWork,
    IQueryHandler<TeamExistsQuery, bool> _teamExists,
    IQueryHandler<GetDivisionQuery, DivisionDetail> _getDivision)
    : ICommandHandler<AddTeamToSeasonCommand>
{
    public async Task<ErrorOr<Success>> HandleAsync(
        AddTeamToSeasonCommand command, CancellationToken cancellationToken = default)
    {
        var seasonId = new SeasonId(command.LeagueId, command.Year);

        // 1. Verify team exists.
        var teamCheck = await _teamExists.HandleAsync(
            new TeamExistsQuery(command.TeamId), cancellationToken);
        if (teamCheck.IsError) return teamCheck.Errors;
        if (!teamCheck.Value)
            return Error.Validation("AddTeamToSeason.TeamNotFound",
                $"Team {command.TeamId.Value} does not exist.");

        // 2. Get division details (validates it exists and derives ConferenceId + owning league).
        var divisionResult = await _getDivision.HandleAsync(
            new GetDivisionQuery(command.DivisionId), cancellationToken);
        if (divisionResult.IsError)
            return Error.Validation("AddTeamToSeason.DivisionNotFound",
                $"Division {command.DivisionId.Value} does not exist.");

        var division = divisionResult.Value;

        // 3. Confirm division belongs to the requested league.
        if (division.LeagueId != command.LeagueId)
            return Error.Validation("AddTeamToSeason.DivisionLeagueMismatch",
                $"Division {command.DivisionId.Value} does not belong to league {command.LeagueId.Value}.");

        // 4. Load the season and add the team.
        var seasonResult = await _seasonRepo.GetByIdAsync(seasonId, cancellationToken);
        if (seasonResult.IsError) return seasonResult.Errors;

        var addResult = seasonResult.Value.AddTeam(command.TeamId, command.DivisionId, division.ConferenceId);
        if (addResult.IsError) return addResult.Errors;

        return await _unitOfWork.CommitAsync(cancellationToken);
    }
}
