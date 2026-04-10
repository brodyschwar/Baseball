using SeasonService.Domain.ValueObjects;

namespace SeasonService.Application.Abstractions.ExternalServices;

/// <summary>
/// Result returned by <see cref="ILeagueServiceClient.GetDivisionAsync"/>. Carries
/// enough data to populate <c>TeamSeason.ConferenceId</c> without a second round-trip.
/// </summary>
public record DivisionDetail(
    DivisionId  DivisionId,
    ConferenceId ConferenceId,
    LeagueId    LeagueId);
