using Microsoft.EntityFrameworkCore;
using Npgsql;
using NpgsqlTypes;
using TeamService.Infrastructure.Abstractions;
using TeamService.Infrastructure.Persistence;

namespace TeamService.Infrastructure.Queries.Team.ResolveTeamByName;

/// <summary>
/// Raw-SQL trigram search over <c>team_aliases</c>. The <c>pg_trgm</c> extension and
/// the <c>gin_trgm_ops</c> index on <c>team_aliases.normalized_value</c> are
/// load-bearing — see <c>TeamDbContext.OnModelCreating</c> and the first migration.
///
/// Score comes from PostgreSQL's <c>similarity()</c> directly so callers see the exact
/// number that was used to rank the row. The optional <c>asOfDate</c> filter is applied
/// as a SQL EXISTS subquery against <c>team_identity_periods</c> before the LIMIT.
/// </summary>
internal sealed class TeamAliasFuzzyQuery(TeamDbContext _db) : ITeamAliasFuzzyQuery
{
    public async Task<IReadOnlyList<FuzzyTeamAliasMatch>> SearchAsync(
        string normalizedName,
        DateOnly? asOfDate,
        int limit,
        CancellationToken cancellationToken = default)
    {
        var connection = _db.Database.GetDbConnection();
        if (connection.State != System.Data.ConnectionState.Open)
            await connection.OpenAsync(cancellationToken);

        var sql = """
            SELECT a.team_id, a.value, similarity(a.normalized_value, @normalized) AS score
            FROM team_aliases a
            WHERE a.normalized_value % @normalized
              AND (@asOfDate IS NULL OR EXISTS (
                SELECT 1 FROM team_identity_periods p
                WHERE p.team_id = a.team_id
                  AND p.effective_from <= @asOfDate
                  AND (p.effective_to IS NULL OR p.effective_to > @asOfDate)
              ))
            ORDER BY score DESC
            LIMIT @limit
            """;

        await using var command = (NpgsqlCommand)connection.CreateCommand();
        command.CommandText = sql;
        command.Parameters.Add(new NpgsqlParameter("normalized", NpgsqlDbType.Text) { Value = normalizedName });
        command.Parameters.Add(new NpgsqlParameter("asOfDate", NpgsqlDbType.Date)
            { Value = asOfDate.HasValue ? (object)asOfDate.Value.ToDateTime(TimeOnly.MinValue) : DBNull.Value });
        command.Parameters.Add(new NpgsqlParameter("limit", NpgsqlDbType.Integer) { Value = limit });

        var results = new List<FuzzyTeamAliasMatch>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            results.Add(new FuzzyTeamAliasMatch(
                TeamId: reader.GetGuid(0),
                MatchedAlias: reader.GetString(1),
                Score: reader.GetFloat(2)));
        }
        return results;
    }
}
