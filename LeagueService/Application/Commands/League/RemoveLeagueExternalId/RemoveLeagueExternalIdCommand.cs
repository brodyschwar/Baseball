using LeagueService.Application.Abstractions.Messaging;
using LeagueService.Domain.Enums;
using LeagueService.Domain.ValueObjects;

namespace LeagueService.Application.Commands.League.RemoveLeagueExternalId;

public record RemoveLeagueExternalIdCommand(LeagueId LeagueId, LeagueExternalIdSource Source) : ICommand;
