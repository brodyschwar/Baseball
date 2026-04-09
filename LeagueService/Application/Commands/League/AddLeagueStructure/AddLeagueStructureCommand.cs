using LeagueService.Application.Abstractions.Messaging;
using LeagueService.Domain.ValueObjects;

namespace LeagueService.Application.Commands.League.AddLeagueStructure;

public record AddLeagueStructureCommand(LeagueId LeagueId, DateOnly EffectiveFrom) : ICommand<LeagueStructureId>;
