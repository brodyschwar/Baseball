using TeamService.Application.Abstractions.Messaging;
using TeamService.Domain.ValueObjects;

namespace TeamService.Application.Commands.Team.RegisterTeam;

public record RegisterTeamCommand(
    string? City,
    string Nickname,
    string Abbreviation,
    DateOnly EffectiveFrom,
    IReadOnlyList<TeamExternalId> InitialExternalIds) : ICommand<TeamId>;
