using ErrorOr;
using Microsoft.EntityFrameworkCore;
using TeamService.Application.Team;
using TeamService.Domain.ValueObjects;
using TeamService.Infrastructure.Abstractions;
using TeamService.Infrastructure.Abstractions.Mapping;
using TeamService.Infrastructure.Abstractions.Outbox;
using TeamService.Infrastructure.Persistence;
using TeamService.Infrastructure.Persistence.PersistenceModels;
using DomainTeam = TeamService.Domain.Team.Team;

namespace TeamService.Infrastructure.Repositories;

public sealed class TeamRepository(
    ITeamDbContext _dbContext,
    IMapper<DomainTeam, TeamPersistenceModel> _mapper,
    IRehydrator<TeamPersistenceModel, DomainTeam> _rehydrator,
    IOutboxWriter _outboxWriter)
    : SynchronizedRepository<DomainTeam, TeamId, TeamPersistenceModel>(
        _mapper,
        _rehydrator,
        id => new TeamPersistenceModel { Id = id.Value },
        _outboxWriter)
{
    protected override async Task<ErrorOr<TeamPersistenceModel>> GetPersistenceModelAsync(
        TeamId id,
        CancellationToken cancellationToken)
    {
        var model = await _dbContext.Teams
            .Include(t => t.IdentityPeriods)
            .Include(t => t.Aliases)
            .Include(t => t.ExternalIds)
            .FirstOrDefaultAsync(t => t.Id == id.Value, cancellationToken);

        return model is null
            ? TeamErrors.NotFound(id)
            : model;
    }

    protected override ErrorOr<Success> AddPersistenceModel(TeamPersistenceModel persistenceModel)
    {
        _dbContext.Teams.Add(persistenceModel);
        return Result.Success;
    }

    protected override ErrorOr<Success> UpdatePersistenceModel(TeamPersistenceModel persistenceModel)
    {
        // The model is already tracked from GetPersistenceModelAsync; no explicit Update call needed.
        return Result.Success;
    }

    protected override ErrorOr<Success> DeletePersistenceModel(TeamPersistenceModel stub)
    {
        _dbContext.Teams.Attach(stub);
        _dbContext.Teams.Remove(stub);
        return Result.Success;
    }
}
