using ErrorOr;
using LeagueService.Application.Abstractions.Repositories;
using LeagueService.Domain.ValueObjects;
using LeagueService.Infrastructure.Abstractions;
using LeagueService.Infrastructure.Abstractions.Mapping;
using LeagueService.Infrastructure.Abstractions.Outbox;
using LeagueService.Infrastructure.Persistence.PersistenceModels;
using Microsoft.EntityFrameworkCore;
using DomainLeague = LeagueService.Domain.League.League;

namespace LeagueService.Infrastructure.Repositories;

public sealed class LeagueRepository(
    ILeagueDbContext _dbContext,
    IMapper<DomainLeague, LeaguePersistenceModel> _mapper,
    IRehydrator<LeaguePersistenceModel, DomainLeague> _rehydrator,
    IOutboxWriter _outboxWriter)
    : SynchronizedRepository<DomainLeague, LeagueId, LeaguePersistenceModel>(
        _mapper,
        _rehydrator,
        id => new LeaguePersistenceModel { Id = id.Value },
        _outboxWriter), IRepository<DomainLeague, LeagueId>
{
    protected override async Task<ErrorOr<LeaguePersistenceModel>> GetPersistenceModelAsync(
        LeagueId id,
        CancellationToken cancellationToken)
    {
        var model = await _dbContext.Leagues
            .Include(l => l.Structures)
                .ThenInclude(s => s.Conferences)
                    .ThenInclude(c => c.Divisions)
            .Include(l => l.ExternalIds)
            .FirstOrDefaultAsync(l => l.Id == id.Value, cancellationToken);

        return model is null
            ? Error.NotFound("League.NotFound", $"League {id.Value} was not found.")
            : model;
    }

    protected override ErrorOr<Success> AddPersistenceModel(LeaguePersistenceModel persistenceModel)
    {
        _dbContext.Leagues.Add(persistenceModel);
        return Result.Success;
    }

    protected override ErrorOr<Success> UpdatePersistenceModel(LeaguePersistenceModel persistenceModel)
    {
        // The model is already tracked from GetPersistenceModelAsync; no explicit Update call needed.
        return Result.Success;
    }

    protected override ErrorOr<Success> DeletePersistenceModel(LeaguePersistenceModel stub)
    {
        _dbContext.Leagues.Attach(stub);
        _dbContext.Leagues.Remove(stub);
        return Result.Success;
    }
}
