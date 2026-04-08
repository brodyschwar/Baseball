using Baseball.Contracts.Team.V1;
using ErrorOr;
using TeamService.Application.Abstractions.Messaging;
using TeamService.Domain.ValueObjects;
using TeamService.Infrastructure.Abstractions;

namespace TeamService.Presentation.GRPC.Team.ResolveTeamByName;

/// <summary>
/// Fuzzy name resolution backed by PostgreSQL <c>pg_trgm</c>. Delegates the trigram
/// search to <see cref="ITeamAliasFuzzyQuery"/> so this handler stays free of
/// <c>TeamDbContext</c> and is unit-testable. The optional <c>AsOfDate</c> filter is
/// applied at the SQL level (not as a post-LIMIT filter) via the fuzzy query abstraction.
/// </summary>
public class ResolveTeamByNameQueryHandler(ITeamAliasFuzzyQuery _fuzzyQuery)
    : IQueryHandler<ResolveTeamByNameQuery, ResolveTeamByNameResponse>
{
    private const int DefaultLimit = 10;

    public async Task<ErrorOr<ResolveTeamByNameResponse>> HandleAsync(
        ResolveTeamByNameQuery query, CancellationToken cancellationToken = default)
    {
        var normalized = NameNormalization.Normalize(query.Name);
        var limit = query.Limit > 0 ? query.Limit : DefaultLimit;

        var matches = await _fuzzyQuery.SearchAsync(
            normalized,
            query.AsOfDate,
            limit,
            cancellationToken);

        var response = new ResolveTeamByNameResponse();
        foreach (var match in matches)
        {
            response.Candidates.Add(new ResolveTeamByNameCandidate
            {
                TeamId       = match.TeamId.ToString(),
                Score        = match.Score,
                MatchedAlias = match.MatchedAlias
            });
        }
        return response;
    }
}
