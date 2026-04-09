namespace LeagueService.Domain.Enums;

/// <summary>
/// Known external identifier providers for a league. New sources are added here as
/// ingestion pipelines for additional feeds come online.
/// </summary>
public enum LeagueExternalIdSource
{
    MlbStatsApi = 1,
    Retrosheet = 2,
}
