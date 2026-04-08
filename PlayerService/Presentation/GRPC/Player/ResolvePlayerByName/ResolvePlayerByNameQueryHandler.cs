using Baseball.Contracts.Player.V1;
using ErrorOr;
using PlayerService.Application.Abstractions.Messaging;
using PlayerService.Domain.ValueObjects;
using PlayerService.Infrastructure.Abstractions;

namespace PlayerService.Presentation.GRPC.Player.ResolvePlayerByName;

/// <summary>
/// Fuzzy name resolution backed by PostgreSQL <c>pg_trgm</c>. Delegates the raw-SQL
/// trigram search to <see cref="IPlayerAliasFuzzyQuery"/> so this handler stays free of
/// <c>PlayerDbContext</c> and is unit-testable. Scores are projected from PostgreSQL
/// <c>similarity()</c> directly, and the optional DOB hint is applied as part of the
/// SQL <c>WHERE</c> clause (not as a post-<c>LIMIT</c> filter).
/// </summary>
public class ResolvePlayerByNameQueryHandler(IPlayerAliasFuzzyQuery _fuzzyQuery)
    : IQueryHandler<ResolvePlayerByNameQuery, ResolvePlayerByNameResponse>
{
    private const int DefaultLimit = 10;

    public async Task<ErrorOr<ResolvePlayerByNameResponse>> HandleAsync(
        ResolvePlayerByNameQuery query, CancellationToken cancellationToken = default)
    {
        var normalized = NameNormalization.Normalize(query.Name);
        var limit = query.Limit > 0 ? query.Limit : DefaultLimit;

        var matches = await _fuzzyQuery.SearchAsync(
            normalized,
            query.DateOfBirthHint?.Year,
            limit,
            cancellationToken);

        var response = new ResolvePlayerByNameResponse();
        foreach (var match in matches)
        {
            response.Candidates.Add(new ResolvePlayerByNameCandidate
            {
                PlayerId     = match.PlayerId.ToString(),
                Score        = match.Score,
                MatchedAlias = match.MatchedAlias
            });
        }
        return response;
    }
}
