using Microsoft.EntityFrameworkCore;
using Npgsql;
using NpgsqlTypes;
using PlayerService.Infrastructure.Abstractions;
using PlayerService.Infrastructure.Persistence;

namespace PlayerService.Infrastructure.Queries.Player.ResolvePlayerByName;

/// <summary>
/// Raw-SQL trigram search over <c>player_aliases</c>. The <c>pg_trgm</c> extension and
/// the <c>gin_trgm_ops</c> index on <c>player_aliases.normalized_value</c> are
/// load-bearing — see <c>PlayerDbContext.OnModelCreating</c> and the first migration.
///
/// Score comes from PostgreSQL's <c>similarity()</c> directly so callers see the exact
/// number that was used to rank the row, and the optional DOB-year hint is part of the
/// SQL <c>WHERE</c> (joined to <c>players</c>) so it filters before <c>LIMIT</c>.
/// </summary>
internal sealed class PlayerAliasFuzzyQuery(PlayerDbContext _db) : IPlayerAliasFuzzyQuery
{
    public async Task<IReadOnlyList<FuzzyAliasMatch>> SearchAsync(
        string normalizedName,
        int? dateOfBirthYearHint,
        int limit,
        CancellationToken cancellationToken = default)
    {
        var connection = _db.Database.GetDbConnection();
        if (connection.State != System.Data.ConnectionState.Open)
            await connection.OpenAsync(cancellationToken);

        var sql = @"
            SELECT a.player_id, a.value, similarity(a.normalized_value, @normalized) AS score
            FROM player_aliases a
            JOIN players p ON p.id = a.player_id
            WHERE a.normalized_value % @normalized
              AND (@dobYear = 0 OR EXTRACT(YEAR FROM p.date_of_birth) = @dobYear)
            ORDER BY score DESC
            LIMIT @limit";

        await using var command = (NpgsqlCommand)connection.CreateCommand();
        command.CommandText = sql;
        command.Parameters.Add(new NpgsqlParameter("normalized", NpgsqlDbType.Text) { Value = normalizedName });
        command.Parameters.Add(new NpgsqlParameter("dobYear", NpgsqlDbType.Integer) { Value = dateOfBirthYearHint ?? 0 });
        command.Parameters.Add(new NpgsqlParameter("limit", NpgsqlDbType.Integer) { Value = limit });

        var results = new List<FuzzyAliasMatch>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            results.Add(new FuzzyAliasMatch(
                PlayerId: reader.GetGuid(0),
                MatchedAlias: reader.GetString(1),
                Score: reader.GetFloat(2)));
        }
        return results;
    }
}
