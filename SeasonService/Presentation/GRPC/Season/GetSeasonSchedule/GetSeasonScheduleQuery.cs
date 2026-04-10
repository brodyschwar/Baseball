using Baseball.Contracts.Season.V1;
using SeasonService.Application.Abstractions.Messaging;
using DomainGameType = SeasonService.Domain.Enums.GameType;

namespace SeasonService.Presentation.GRPC.Season.GetSeasonSchedule;

/// <summary><paramref name="GameTypeFilter"/> null means return all game types.</summary>
public record GetSeasonScheduleQuery(
    Guid LeagueId,
    int Year,
    DomainGameType? GameTypeFilter) : IQuery<GetSeasonScheduleResponse>;
