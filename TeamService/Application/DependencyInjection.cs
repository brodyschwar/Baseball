using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using TeamService.Application.Abstractions.Messaging;
using TeamService.Application.Commands.Team.AddTeamAlias;
using TeamService.Application.Commands.Team.AssignTeamExternalId;
using TeamService.Application.Commands.Team.ChangeTeamIdentity;
using TeamService.Application.Commands.Team.PromoteTeamAliasToPrimary;
using TeamService.Application.Commands.Team.RegisterTeam;
using TeamService.Application.Commands.Team.RemoveTeamAlias;
using TeamService.Application.Commands.Team.RemoveTeamExternalId;
using TeamService.Domain.ValueObjects;

namespace TeamService.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // Single shared system clock — handlers that need a clock take TimeProvider
        // and tests substitute a FakeTimeProvider.
        services.TryAddSingleton(TimeProvider.System);

        services.AddScoped<ICommandHandler<RegisterTeamCommand, TeamId>,                RegisterTeamCommandHandler>();
        services.AddScoped<ICommandHandler<ChangeTeamIdentityCommand>,                  ChangeTeamIdentityCommandHandler>();
        services.AddScoped<ICommandHandler<AssignTeamExternalIdCommand>,                AssignTeamExternalIdCommandHandler>();
        services.AddScoped<ICommandHandler<RemoveTeamExternalIdCommand>,                RemoveTeamExternalIdCommandHandler>();
        services.AddScoped<ICommandHandler<AddTeamAliasCommand, TeamAliasId>,           AddTeamAliasCommandHandler>();
        services.AddScoped<ICommandHandler<RemoveTeamAliasCommand>,                     RemoveTeamAliasCommandHandler>();
        services.AddScoped<ICommandHandler<PromoteTeamAliasToPrimaryCommand>,           PromoteTeamAliasToPrimaryCommandHandler>();

        // Command validators — run by the dispatcher pipeline before the handler executes.
        services.AddScoped<IValidator<RegisterTeamCommand>,               RegisterTeamCommandValidator>();
        services.AddScoped<IValidator<ChangeTeamIdentityCommand>,         ChangeTeamIdentityCommandValidator>();
        services.AddScoped<IValidator<AssignTeamExternalIdCommand>,       AssignTeamExternalIdCommandValidator>();
        services.AddScoped<IValidator<RemoveTeamExternalIdCommand>,       RemoveTeamExternalIdCommandValidator>();
        services.AddScoped<IValidator<AddTeamAliasCommand>,               AddTeamAliasCommandValidator>();
        services.AddScoped<IValidator<RemoveTeamAliasCommand>,            RemoveTeamAliasCommandValidator>();
        services.AddScoped<IValidator<PromoteTeamAliasToPrimaryCommand>,  PromoteTeamAliasToPrimaryCommandValidator>();

        return services;
    }
}
