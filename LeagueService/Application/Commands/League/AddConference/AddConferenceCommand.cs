using LeagueService.Application.Abstractions.Messaging;
using LeagueService.Domain.ValueObjects;

namespace LeagueService.Application.Commands.League.AddConference;

public record AddConferenceCommand(
    LeagueId LeagueId,
    LeagueStructureId StructureId,
    string Name) : ICommand<ConferenceId>;
