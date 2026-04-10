using SeasonService.Domain.ValueObjects;

namespace SeasonService.Application.Queries;

public record DivisionDetail(
    DivisionId   DivisionId,
    ConferenceId ConferenceId,
    LeagueId     LeagueId);
