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
        [EntityType.League]        = 1,
        [EntityType.Conference]    = 2,
        [EntityType.Division]      = 3,
        [EntityType.Team]          = 4,
        [EntityType.Stadium]       = 4,
        [EntityType.Season]        = 5,
        [EntityType.TeamSeason]    = 6,
        [EntityType.ScheduledGame] = 7,
    };

    public static int For(EntityType entityType) => Priorities[entityType];

    public static IReadOnlyDictionary<EntityType, int> All => Priorities;
}
