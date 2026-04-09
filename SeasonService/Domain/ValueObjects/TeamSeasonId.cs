namespace SeasonService.Domain.ValueObjects;

/// <summary>
/// Composite identity for a team's participation in a season. The combination of
/// TeamId and SeasonId is the natural key; no standalone GUID is assigned.
/// Persisted as a <c>(team_id, league_id, year)</c> compound primary key.
/// </summary>
public record struct TeamSeasonId(TeamId TeamId, SeasonId SeasonId);
