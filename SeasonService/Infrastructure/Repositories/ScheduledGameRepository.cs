using ErrorOr;
using Microsoft.EntityFrameworkCore;
using SeasonService.Application.Abstractions.Repositories;
using SeasonService.Domain.ValueObjects;
using SeasonService.Infrastructure.Abstractions;
using SeasonService.Infrastructure.Abstractions.Mapping;
using SeasonService.Infrastructure.Abstractions.Outbox;
using SeasonService.Infrastructure.Persistence.PersistenceModels;
using DomainGame = SeasonService.Domain.ScheduledGame.ScheduledGame;

namespace SeasonService.Infrastructure.Repositories;

public sealed class ScheduledGameRepository(
    ISeasonDbContext _dbContext,
    IMapper<DomainGame, ScheduledGamePersistenceModel> _mapper,
    IRehydrator<ScheduledGamePersistenceModel, DomainGame> _rehydrator,
    IOutboxWriter _outboxWriter)
    : SynchronizedRepository<DomainGame, ScheduledGameId, ScheduledGamePersistenceModel>(
        _mapper,
        _rehydrator,
        id => new ScheduledGamePersistenceModel { Id = id.Value },
        _outboxWriter),
      IRepository<DomainGame, ScheduledGameId>
{
    protected override async Task<ErrorOr<ScheduledGamePersistenceModel>> GetPersistenceModelAsync(
        ScheduledGameId id, CancellationToken cancellationToken)
    {
        var model = await _dbContext.ScheduledGames
            .FirstOrDefaultAsync(g => g.Id == id.Value, cancellationToken);

        return model is null
            ? Error.NotFound("ScheduledGame.NotFound",
                $"Scheduled game {id.Value} not found.")
            : model;
    }

    protected override ErrorOr<Success> AddPersistenceModel(ScheduledGamePersistenceModel persistenceModel)
    {
        _dbContext.ScheduledGames.Add(persistenceModel);
        return Result.Success;
    }

    protected override ErrorOr<Success> UpdatePersistenceModel(ScheduledGamePersistenceModel persistenceModel)
    {
        // Already tracked from GetPersistenceModelAsync — no explicit Update needed.
        return Result.Success;
    }

    protected override ErrorOr<Success> DeletePersistenceModel(ScheduledGamePersistenceModel stub)
    {
        _dbContext.ScheduledGames.Attach(stub);
        _dbContext.ScheduledGames.Remove(stub);
        return Result.Success;
    }

}
