using LeagueService.Application.Abstractions.Messaging;
using LeagueService.Domain.ValueObjects;

namespace LeagueService.Application.Commands.League.DeactivateLeagueStructure;

public record DeactivateLeagueStructureCommand(
    LeagueId LeagueId,
    LeagueStructureId StructureId,
    DateOnly EffectiveTo) : ICommand;
