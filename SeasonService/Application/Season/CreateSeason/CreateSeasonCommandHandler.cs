using ErrorOr;
using SeasonService.Application.Abstractions.Messaging;
using SeasonService.Application.Abstractions.Repositories;
using SeasonService.Application.Queries;
using SeasonService.Domain.ValueObjects;
using DomainSeason = SeasonService.Domain.Season.Season;

namespace SeasonService.Application.Season.CreateSeason;

public class CreateSeasonCommandHandler(
    IRepository<DomainSeason, SeasonId> _seasonRepo,
    IUnitOfWork _unitOfWork,
    IQueryHandler<LeagueExistsQuery, bool> _leagueExists,
    IQueryHandler<SeasonExistsQuery, bool> _seasonExists,
    TimeProvider _timeProvider)
    : ICommandHandler<CreateSeasonCommand>
{
    public async Task<ErrorOr<Success>> HandleAsync(
        CreateSeasonCommand command, CancellationToken cancellationToken = default)
    {
        // 1. Verify the league exists.
        var leagueCheck = await _leagueExists.HandleAsync(
            new LeagueExistsQuery(command.LeagueId), cancellationToken);
        if (leagueCheck.IsError) return leagueCheck.Errors;
        if (!leagueCheck.Value)
            return Error.Validation("CreateSeason.LeagueNotFound",
                $"League {command.LeagueId.Value} does not exist.");

        // 2. Detect duplicate season.
        var seasonId = new SeasonId(command.LeagueId, command.Year);
        var existsCheck = await _seasonExists.HandleAsync(
            new SeasonExistsQuery(seasonId), cancellationToken);
        if (existsCheck.IsError) return existsCheck.Errors;
        if (existsCheck.Value)
            return Error.Conflict("CreateSeason.AlreadyExists",
                $"A season already exists for league {command.LeagueId.Value} / {command.Year}.");

        // 3. Create the season aggregate.
        var createResult = DomainSeason.Create(command.LeagueId, command.Year, _timeProvider);
        if (createResult.IsError) return createResult.Errors;

        var addResult = await _seasonRepo.AddAsync(createResult.Value, cancellationToken);
        if (addResult.IsError) return addResult.Errors;

        return await _unitOfWork.CommitAsync(cancellationToken);
    }
}
