using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using LeagueService.Application.Abstractions.Messaging;
using LeagueService.Application.Commands.League.RegisterLeague;
using LeagueService.Application.Commands.League.AddLeagueStructure;
using LeagueService.Application.Commands.League.DeactivateLeagueStructure;
using LeagueService.Application.Commands.League.AddConference;
using LeagueService.Application.Commands.League.AddDivision;
using LeagueService.Application.Commands.League.RenameLeague;
using LeagueService.Application.Commands.League.RenameConference;
using LeagueService.Application.Commands.League.RenameDivision;
using LeagueService.Application.Commands.League.AssignLeagueExternalId;
using LeagueService.Application.Commands.League.RemoveLeagueExternalId;
using LeagueService.Domain.ValueObjects;

namespace LeagueService.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);

        services.AddScoped<ICommandHandler<RegisterLeagueCommand, LeagueId>,               RegisterLeagueCommandHandler>();
        services.AddScoped<ICommandHandler<AddLeagueStructureCommand, LeagueStructureId>,  AddLeagueStructureCommandHandler>();
        services.AddScoped<ICommandHandler<DeactivateLeagueStructureCommand>,              DeactivateLeagueStructureCommandHandler>();
        services.AddScoped<ICommandHandler<AddConferenceCommand, ConferenceId>,            AddConferenceCommandHandler>();
        services.AddScoped<ICommandHandler<AddDivisionCommand, DivisionId>,                AddDivisionCommandHandler>();
        services.AddScoped<ICommandHandler<RenameLeagueCommand>,                           RenameLeagueCommandHandler>();
        services.AddScoped<ICommandHandler<RenameConferenceCommand>,                       RenameConferenceCommandHandler>();
        services.AddScoped<ICommandHandler<RenameDivisionCommand>,                         RenameDivisionCommandHandler>();
        services.AddScoped<ICommandHandler<AssignLeagueExternalIdCommand>,                 AssignLeagueExternalIdCommandHandler>();
        services.AddScoped<ICommandHandler<RemoveLeagueExternalIdCommand>,                 RemoveLeagueExternalIdCommandHandler>();

        return services;
    }
}
