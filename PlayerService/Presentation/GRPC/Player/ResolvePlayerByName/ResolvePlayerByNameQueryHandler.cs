using Baseball.Contracts.Player.V1;
using ErrorOr;
using Microsoft.EntityFrameworkCore;
using PlayerService.Application.Abstractions.Messaging;
using PlayerService.Domain.ValueObjects;
using PlayerService.Infrastructure.Persistence;

namespace PlayerService.Presentation.GRPC.Player.ResolvePlayerByName;

/// <summary>
/// Fuzzy name resolution backed by PostgreSQL <c>pg_trgm</c>. Normalizes the input,
/// matches against <c>player_aliases.normalized_value</c> using the <c>%</c> operator,
/// scores with <c>similarity()</c>, and returns the top-N candidates.
/// </summary>
public class ResolvePlayerByNameQueryHandler(PlayerDbContext _db)
    : IQueryHandler<ResolvePlayerByNameQuery, ResolvePlayerByNameResponse>
{
    private const int DefaultLimit = 10;

    public async Task<ErrorOr<ResolvePlayerByNameResponse>> HandleAsync(
        ResolvePlayerByNameQuery query, CancellationToken cancellationToken = default)
    {
        var normalized = NameNormalization.Normalize(query.Name);
        var limit = query.Limit > 0 ? query.Limit : DefaultLimit;

        // Trigram similarity scan. The pg_trgm extension and gin_trgm_ops index on
        // player_aliases.normalized_value must exist (created in migration).
        var aliasRows = await _db.PlayerAliases
            .FromSqlInterpolated($@"
                SELECT a.id, a.player_id, a.value, a.normalized_value, a.source, a.is_primary
                FROM player_aliases a
                WHERE a.normalized_value % {normalized}
                ORDER BY similarity(a.normalized_value, {normalized}) DESC
                LIMIT {limit}")
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        if (aliasRows.Count == 0)
            return new ResolvePlayerByNameResponse();

        // Optional DOB-hint filter — narrows by year if provided.
        var playerIds = aliasRows.Select(a => a.PlayerId).Distinct().ToArray();
        var playersById = await _db.Players
            .AsNoTracking()
            .Where(p => playerIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, cancellationToken);

        IEnumerable<Infrastructure.Persistence.PersistenceModels.PlayerAliasPersistenceModel> filtered = aliasRows;
        if (query.DateOfBirthHint is { } hint)
            filtered = aliasRows.Where(a =>
                playersById.TryGetValue(a.PlayerId, out var p) && p.DateOfBirth.Year == hint.Year);

        // Recompute scores in-process so we can return them in the response. Cheap
        // for top-N rows; for larger N consider projecting score from SQL.
        var response = new ResolvePlayerByNameResponse();
        foreach (var alias in filtered)
        {
            var score = TrigramSimilarity(alias.NormalizedValue, normalized);
            response.Candidates.Add(new ResolvePlayerByNameCandidate
            {
                PlayerId      = alias.PlayerId.ToString(),
                Score         = score,
                MatchedAlias  = alias.Value
            });
        }

        return response;
    }

    /// <summary>
    /// Cheap in-process trigram similarity used to surface a comparable score in the
    /// response. The actual ranking is done in PostgreSQL via <c>similarity()</c> in
    /// the SQL above; this is just for the wire-level <c>score</c> field.
    /// </summary>
    private static double TrigramSimilarity(string a, string b)
    {
        if (string.IsNullOrEmpty(a) || string.IsNullOrEmpty(b)) return 0;
        var trigramsA = Trigrams(a);
        var trigramsB = Trigrams(b);
        if (trigramsA.Count == 0 || trigramsB.Count == 0) return 0;
        var intersect = trigramsA.Intersect(trigramsB).Count();
        var union = trigramsA.Union(trigramsB).Count();
        return (double)intersect / union;
    }

    private static HashSet<string> Trigrams(string value)
    {
        var padded = $"  {value} ";
        var set = new HashSet<string>();
        for (var i = 0; i <= padded.Length - 3; i++)
            set.Add(padded.Substring(i, 3));
        return set;
    }
}
