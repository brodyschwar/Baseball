using ErrorOr;
using Microsoft.EntityFrameworkCore;
using StadiumService.Application.Stadium;
using StadiumService.Domain.ValueObjects;
using StadiumService.Infrastructure.Abstractions;
using StadiumService.Infrastructure.Abstractions.Mapping;
using StadiumService.Infrastructure.Abstractions.Outbox;
using StadiumService.Infrastructure.Persistence.PersistenceModels;
using DomainStadium = StadiumService.Domain.Stadium.Stadium;

namespace StadiumService.Infrastructure.Repositories;

public sealed class StadiumRepository(
    IStadiumDbContext _dbContext,
    IMapper<DomainStadium, StadiumPersistenceModel> _mapper,
    IRehydrator<StadiumPersistenceModel, DomainStadium> _rehydrator,
    IOutboxWriter _outboxWriter)
    : SynchronizedRepository<DomainStadium, StadiumId, StadiumPersistenceModel>(
        _mapper,
        _rehydrator,
        id => new StadiumPersistenceModel { Id = id.Value },
        _outboxWriter)
{
    protected override async Task<ErrorOr<StadiumPersistenceModel>> GetPersistenceModelAsync(
        StadiumId id,
        CancellationToken cancellationToken)
    {
        var model = await _dbContext.Stadiums
            .Include(s => s.ExternalIds)
            .Include(s => s.AttributePeriods)
            .FirstOrDefaultAsync(s => s.Id == id.Value, cancellationToken);

        return model is null
            ? StadiumErrors.NotFound(id)
            : model;
    }

    protected override ErrorOr<Success> AddPersistenceModel(StadiumPersistenceModel persistenceModel)
    {
        _dbContext.Stadiums.Add(persistenceModel);
        return Result.Success;
    }

    protected override ErrorOr<Success> UpdatePersistenceModel(StadiumPersistenceModel persistenceModel)
    {
        // The model is already tracked from GetPersistenceModelAsync; no explicit Update call needed.
        return Result.Success;
    }

    protected override ErrorOr<Success> DeletePersistenceModel(StadiumPersistenceModel stub)
    {
        _dbContext.Stadiums.Attach(stub);
        _dbContext.Stadiums.Remove(stub);
        return Result.Success;
    }
}
