using SeasonService.Domain;
using SeasonService.Domain.Events;
using SeasonService.Infrastructure.Abstractions.Outbox;
using Contract = Baseball.Contracts.Season.Events;

namespace SeasonService.Application.Mappers;

/// <summary>
/// Maps internal <see cref="IDomainEvent"/>s to the public
/// <c>Baseball.Contracts.Season.Events.*</c> integration events that get serialized
/// into the outbox payload and ultimately published downstream.
/// </summary>
public sealed class SeasonOutboxEventMapper : IOutboxEventMapper
{
    public object ToContract(IDomainEvent domainEvent) => domainEvent switch
    {
        SeasonCreated e => new Contract.SeasonCreated(
            LeagueId:    e.SeasonId.LeagueId.Value,
            Year:        e.SeasonId.Year,
            OccurredAt:  e.OccurredAt),

        TeamAddedToSeason e => new Contract.TeamAddedToSeason(
            LeagueId:     e.SeasonId.LeagueId.Value,
            Year:         e.SeasonId.Year,
            TeamId:       e.TeamId.Value,
            DivisionId:   e.DivisionId.Value,
            ConferenceId: e.ConferenceId.Value,
            OccurredAt:   e.OccurredAt),

        TeamRemovedFromSeason e => new Contract.TeamRemovedFromSeason(
            LeagueId:   e.SeasonId.LeagueId.Value,
            Year:       e.SeasonId.Year,
            TeamId:     e.TeamId.Value,
            OccurredAt: e.OccurredAt),

        GameScheduled e => new Contract.GameScheduled(
            ScheduledGameId: e.ScheduledGameId.Value,
            LeagueId:        e.SeasonId.LeagueId.Value,
            Year:            e.SeasonId.Year,
            HomeTeamId:      e.HomeTeamId.Value,
            AwayTeamId:      e.AwayTeamId.Value,
            StadiumId:       e.StadiumId.Value,
            ScheduledAt:     e.ScheduledAt,
            GameType:        (Contract.GameType)(int)e.GameType,
            OccurredAt:      e.OccurredAt),

        GameRescheduled e => new Contract.GameRescheduled(
            ScheduledGameId:    e.ScheduledGameId.Value,
            LeagueId:           e.SeasonId.LeagueId.Value,
            Year:               e.SeasonId.Year,
            PreviousScheduledAt: e.PreviousScheduledAt,
            NewScheduledAt:     e.NewScheduledAt,
            OccurredAt:         e.OccurredAt),

        GameCancelled e => new Contract.GameCancelled(
            ScheduledGameId: e.ScheduledGameId.Value,
            LeagueId:        e.SeasonId.LeagueId.Value,
            Year:            e.SeasonId.Year,
            OccurredAt:      e.OccurredAt),

        GamePostponed e => new Contract.GamePostponed(
            ScheduledGameId:     e.ScheduledGameId.Value,
            LeagueId:            e.SeasonId.LeagueId.Value,
            Year:                e.SeasonId.Year,
            OriginalScheduledAt: e.OriginalScheduledAt,
            OccurredAt:          e.OccurredAt),

        _ => throw new InvalidOperationException(
            $"No outbox contract mapping defined for domain event '{domainEvent.GetType().Name}'.")
    };
}
