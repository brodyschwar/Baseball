namespace SeasonService.Domain.ValueObjects;

/// <summary>
/// Composite identity for a season: the combination of a league and a calendar year
/// uniquely identifies a season. There is no standalone GUID — the natural key is the
/// key. Persisted as a <c>(league_id UUID, year INT)</c> compound primary key.
/// </summary>
public record struct SeasonId(LeagueId LeagueId, int Year);
