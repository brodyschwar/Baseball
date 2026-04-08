namespace TeamService.Infrastructure.Abstractions;

/// <summary>
/// Narrow read-only abstraction over the <c>team_aliases</c> trigram search path.
/// Lives behind an interface so the <c>ResolveTeamByName</c> handler stays testable
/// (no <c>TeamDbContext</c> dependency) and so the raw SQL — which can't be expressed
/// through EF — is contained in the Infrastructure layer.
/// </summary>
public interface ITeamAliasFuzzyQuery
{
    /// <summary>
    /// Returns the top <paramref name="limit"/> alias matches for
    /// <paramref name="normalizedName"/>, ranked by PostgreSQL <c>similarity()</c>.
    /// When <paramref name="asOfDate"/> is supplied, only teams with an identity period
    /// active on that date are included in the results.
    /// </summary>
    Task<IReadOnlyList<FuzzyTeamAliasMatch>> SearchAsync(
        string normalizedName,
        DateOnly? asOfDate,
        int limit,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// One row of the trigram search result. <see cref="Score"/> comes straight from
/// PostgreSQL's <c>similarity()</c> so the wire-level score is consistent with the
/// ranking that produced the row.
/// </summary>
public sealed record FuzzyTeamAliasMatch(Guid TeamId, string MatchedAlias, double Score);
