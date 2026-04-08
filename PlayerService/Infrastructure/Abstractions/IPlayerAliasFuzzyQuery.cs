namespace PlayerService.Infrastructure.Abstractions;

/// <summary>
/// Narrow read-only abstraction over the <c>player_aliases</c> trigram search path.
/// Lives behind an interface so the <c>ResolvePlayerByName</c> handler stays testable
/// (no <c>PlayerDbContext</c> dependency) and so the raw SQL — which can't be expressed
/// through EF — is contained in the Infrastructure layer.
/// </summary>
public interface IPlayerAliasFuzzyQuery
{
    /// <summary>
    /// Returns the top <paramref name="limit"/> alias matches for
    /// <paramref name="normalizedName"/>, ranked by PostgreSQL <c>similarity()</c>.
    /// When <paramref name="dateOfBirthYearHint"/> is supplied it is applied as a SQL
    /// <c>WHERE</c> filter against the joined <c>players</c> row, before the
    /// <c>LIMIT</c>, so common names cannot crowd the right player out of the result.
    /// </summary>
    Task<IReadOnlyList<FuzzyAliasMatch>> SearchAsync(
        string normalizedName,
        int? dateOfBirthYearHint,
        int limit,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// One row of the trigram search result. <see cref="Score"/> comes straight from
/// PostgreSQL's <c>similarity()</c> so the wire-level score is consistent with the
/// ranking that produced the row.
/// </summary>
public sealed record FuzzyAliasMatch(Guid PlayerId, string MatchedAlias, double Score);
