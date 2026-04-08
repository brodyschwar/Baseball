using TeamService.Application.Abstractions.Messaging;
using TeamService.Domain.Enums;
using TeamService.Domain.ValueObjects;

namespace TeamService.Application.Commands.Team.ChangeTeamIdentity;

public record ChangeTeamIdentityCommand(
    TeamId TeamId,
    string? City,
    string Nickname,
    string Abbreviation,
    DateOnly EffectiveFrom,
    IdentityChangeReason ChangeReason) : ICommand;
