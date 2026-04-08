namespace PlayerService.Domain.Enums;

/// <summary>
/// Known external identifier providers for a player. New sources are added here as
/// ingestion pipelines for additional feeds come online.
/// </summary>
public enum PlayerExternalIdSource
{
    MlbStatsApi = 1,
    Retrosheet = 2,
}
