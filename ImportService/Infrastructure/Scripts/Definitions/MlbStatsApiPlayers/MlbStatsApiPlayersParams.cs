using ImportService.Application.Abstractions.Scripts;

namespace ImportService.Infrastructure.Scripts.Definitions.MlbStatsApiPlayers;

public sealed record MlbStatsApiPlayersParams(
    int SeasonFrom,
    int SeasonTo
) : ScriptParameters;
