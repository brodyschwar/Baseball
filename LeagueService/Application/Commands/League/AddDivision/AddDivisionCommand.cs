using LeagueService.Application.Abstractions.Messaging;
using LeagueService.Domain.ValueObjects;

namespace LeagueService.Application.Commands.League.AddDivision;

public record AddDivisionCommand(
    LeagueId LeagueId,
    LeagueStructureId StructureId,
    ConferenceId ConferenceId,
    string Name) : ICommand<DivisionId>;
