using LeagueService.Application.Abstractions.Messaging;
using LeagueService.Domain.ValueObjects;

namespace LeagueService.Application.Commands.League.RenameConference;

public record RenameConferenceCommand(LeagueId LeagueId, ConferenceId ConferenceId, string NewName) : ICommand;
