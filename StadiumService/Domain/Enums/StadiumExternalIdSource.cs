namespace StadiumService.Domain.Enums;

/// <summary>
/// Known external identifier providers for a stadium. New sources are added here as
/// ingestion pipelines for additional feeds come online.
/// </summary>
public enum StadiumExternalIdSource
{
    MlbStatsApi = 1,
    Retrosheet  = 2,
}
