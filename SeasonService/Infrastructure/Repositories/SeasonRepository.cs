using ErrorOr;
using Microsoft.EntityFrameworkCore;
using SeasonService.Application.Abstractions.Repositories;
using SeasonService.Domain.ValueObjects;
using SeasonService.Infrastructure.Abstractions;
using SeasonService.Infrastructure.Abstractions.Mapping;
using SeasonService.Infrastructure.Abstractions.Outbox;
using SeasonService.Infrastructure.Persistence.PersistenceModels;
using DomainSeason = SeasonService.Domain.Season.Season;

namespace SeasonService.Infrastructure.Repositories;

public sealed class SeasonRepository(
    ISeasonDbContext _dbContext,
    IMapper<DomainSeason, SeasonPersistenceModel> _mapper,
    IRehydrator<SeasonPersistenceModel, DomainSeason> _rehydrator,
    IOutboxWriter _outboxWriter)
    : SynchronizedRepository<DomainSeason, SeasonId, SeasonPersistenceModel>(
        _mapper,
        _rehydrator,
        id => new SeasonPersistenceModel { LeagueId = id.LeagueId.Value, Year = id.Year },
        _outboxWriter),
      ISeasonRepository
{
    protected override async Task<ErrorOr<SeasonPersistenceModel>> GetPersistenceModelAsync(
        SeasonId id, CancellationToken cancellationToken)
    {
        var model = await _dbContext.Seasons
            .Include(s => s.TeamSeasons)
            .FirstOrDefaultAsync(
                s => s.LeagueId == id.LeagueId.Value && s.Year == id.Year,
                cancellationToken);

        return model is null
            ? Error.NotFound("Season.NotFound",
                $"Season ({id.LeagueId.Value}, {id.Year}) not found.")
            : model;
    }

    protected override ErrorOr<Success> AddPersistenceModel(SeasonPersistenceModel persistenceModel)
    {
        _dbContext.Seasons.Add(persistenceModel);
        return Result.Success;
    }

    protected override ErrorOr<Success> UpdatePersistenceModel(SeasonPersistenceModel persistenceModel)
    {
        // Already tracked from GetPersistenceModelAsync — no explicit Update needed.
        return Result.Success;
    }

    protected override ErrorOr<Success> DeletePersistenceModel(SeasonPersistenceModel stub)
    {
        _dbContext.Seasons.Attach(stub);
        _dbContext.Seasons.Remove(stub);
        return Result.Success;
    }

    public async Task<ErrorOr<bool>> ExistsAsync(SeasonId id, CancellationToken ct = default)
    {
        var exists = await _dbContext.Seasons
            .AnyAsync(s => s.LeagueId == id.LeagueId.Value && s.Year == id.Year, ct);
        return exists;
    }
}
