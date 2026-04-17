using ImportService.Domain.Enums;

namespace ImportService.Application;

/// <summary>
/// Defines the processing order for entity types. The polling worker must not dispatch
/// rows at priority N while rows at any priority &lt; N remain Pending or Processing.
/// </summary>
public static class ImportPriority
{
    private static readonly Dictionary<EntityType, int> Priorities = new()
    {
        [EntityType.Team]          = 1,
        [EntityType.Stadium]       = 1,
        [EntityType.Season]        = 2,
        [EntityType.TeamSeason]    = 3,
        [EntityType.ScheduledGame] = 4,
    };

    public static int For(EntityType entityType) => Priorities[entityType];

    public static IReadOnlyDictionary<EntityType, int> All => Priorities;
}
