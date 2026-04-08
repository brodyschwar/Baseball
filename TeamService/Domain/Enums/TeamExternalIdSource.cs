namespace TeamService.Domain.Enums;

/// <summary>
/// Known external identifier providers for a team. New sources are added here as
/// ingestion pipelines for additional feeds come online.
/// </summary>
public enum TeamExternalIdSource
{
    MlbStatsApi = 1,
    Retrosheet = 2,
    RetroId = 3,
}
