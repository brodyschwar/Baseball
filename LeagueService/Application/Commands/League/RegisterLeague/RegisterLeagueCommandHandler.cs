using ErrorOr;
using LeagueService.Application.Abstractions.Messaging;
using LeagueService.Application.Abstractions.Repositories;
using LeagueService.Domain.League;
using LeagueService.Domain.ValueObjects;
using DomainLeague = LeagueService.Domain.League.League;

namespace LeagueService.Application.Commands.League.RegisterLeague;

public class RegisterLeagueCommandHandler(
    IRepository<DomainLeague, LeagueId> _repository,
    IUnitOfWork _unitOfWork,
    TimeProvider _timeProvider)
    : ICommandHandler<RegisterLeagueCommand, LeagueId>
{
    public async Task<ErrorOr<LeagueId>> HandleAsync(
        RegisterLeagueCommand command, CancellationToken cancellationToken = default)
    {
        var registerResult = DomainLeague.Register(command.Name, command.Abbreviation, _timeProvider);
        if (registerResult.IsError) return registerResult.Errors;

        var league = registerResult.Value;

        var addResult = await _repository.AddAsync(league, cancellationToken);
        if (addResult.IsError) return addResult.Errors;

        var commitResult = await _unitOfWork.CommitAsync(cancellationToken);
        if (commitResult.IsError)
        {
            if (commitResult.Errors.Any(e => e.Code == IUnitOfWork.UniqueViolationCode))
                return LeagueDomainErrors.AbbreviationConflict(command.Abbreviation);

            return commitResult.Errors;
        }

        return league.Id;
    }
}
