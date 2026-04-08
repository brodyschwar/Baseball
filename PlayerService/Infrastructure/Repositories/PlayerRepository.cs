using ErrorOr;
using Microsoft.EntityFrameworkCore;
using PlayerService.Application.Player;
using PlayerService.Domain.ValueObjects;
using PlayerService.Infrastructure.Abstractions;
using PlayerService.Infrastructure.Abstractions.Mapping;
using PlayerService.Infrastructure.Abstractions.Outbox;
using PlayerService.Infrastructure.Persistence.PersistenceModels;
using DomainPlayer = PlayerService.Domain.Player.Player;

namespace PlayerService.Infrastructure.Repositories;

public sealed class PlayerRepository(
    IPlayerDbContext _dbContext,
    IMapper<DomainPlayer, PlayerPersistenceModel> _mapper,
    IRehydrator<PlayerPersistenceModel, DomainPlayer> _rehydrator,
    IOutboxWriter _outboxWriter)
    : SynchronizedRepository<DomainPlayer, PlayerId, PlayerPersistenceModel>(
        _mapper,
        _rehydrator,
        id => new PlayerPersistenceModel { Id = id.Value },
        _outboxWriter)
{
    protected override async Task<ErrorOr<PlayerPersistenceModel>> GetPersistenceModelAsync(
        PlayerId id,
        CancellationToken cancellationToken)
    {
        var model = await _dbContext.Players
            .Include(p => p.Aliases)
            .Include(p => p.StatusPeriods)
            .Include(p => p.ExternalIds)
            .FirstOrDefaultAsync(p => p.Id == id.Value, cancellationToken);

        return model is null
            ? PlayerErrors.NotFound(id)
            : model;
    }

    protected override ErrorOr<Success> AddPersistenceModel(PlayerPersistenceModel persistenceModel)
    {
        _dbContext.Players.Add(persistenceModel);
        return Result.Success;
    }

    protected override ErrorOr<Success> UpdatePersistenceModel(PlayerPersistenceModel persistenceModel)
    {
        // The model is already tracked from GetPersistenceModelAsync; no explicit Update call needed.
        return Result.Success;
    }

    protected override ErrorOr<Success> DeletePersistenceModel(PlayerPersistenceModel stub)
    {
        _dbContext.Players.Attach(stub);
        _dbContext.Players.Remove(stub);
        return Result.Success;
    }
}
