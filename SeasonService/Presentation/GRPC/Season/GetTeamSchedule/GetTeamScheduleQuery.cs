using Baseball.Contracts.Season.V1;
using SeasonService.Application.Abstractions.Messaging;
using DomainGameType = SeasonService.Domain.Enums.GameType;

namespace SeasonService.Presentation.GRPC.Season.GetTeamSchedule;

public record GetTeamScheduleQuery(
    Guid LeagueId,
    int Year,
    Guid TeamId,
    DomainGameType? GameTypeFilter) : IQuery<GetTeamScheduleResponse>;
