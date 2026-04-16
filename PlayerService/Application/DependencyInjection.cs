using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using PlayerService.Application.Abstractions.Messaging;
using PlayerService.Application.Commands.Player.AddPlayerAlias;
using PlayerService.Application.Commands.Player.AssignPlayerExternalId;
using PlayerService.Application.Commands.Player.ChangePlayerStatus;
using PlayerService.Application.Commands.Player.InsertPlayerStatusPeriod;
using PlayerService.Application.Commands.Player.PromotePlayerAliasToPrimary;
using PlayerService.Application.Commands.Player.RemovePlayerStatusPeriod;
using PlayerService.Application.Commands.Player.RegisterPlayer;
using PlayerService.Application.Commands.Player.RemovePlayerAlias;
using PlayerService.Application.Commands.Player.RemovePlayerExternalId;
using PlayerService.Application.Commands.Player.UpdatePlayerCoreAttributes;
using PlayerService.Domain.ValueObjects;

namespace PlayerService.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // Single shared system clock — handlers that need a clock take TimeProvider
        // and tests substitute a FakeTimeProvider.
        services.TryAddSingleton(TimeProvider.System);

        services.AddScoped<ICommandHandler<RegisterPlayerCommand, PlayerId>, RegisterPlayerCommandHandler>();
        services.AddScoped<ICommandHandler<UpdatePlayerCoreAttributesCommand>, UpdatePlayerCoreAttributesCommandHandler>();
        services.AddScoped<ICommandHandler<AssignPlayerExternalIdCommand>, AssignPlayerExternalIdCommandHandler>();
        services.AddScoped<ICommandHandler<RemovePlayerExternalIdCommand>, RemovePlayerExternalIdCommandHandler>();
        services.AddScoped<ICommandHandler<AddPlayerAliasCommand, PlayerAliasId>, AddPlayerAliasCommandHandler>();
        services.AddScoped<ICommandHandler<RemovePlayerAliasCommand>, RemovePlayerAliasCommandHandler>();
        services.AddScoped<ICommandHandler<PromotePlayerAliasToPrimaryCommand>, PromotePlayerAliasToPrimaryCommandHandler>();
        services.AddScoped<ICommandHandler<ChangePlayerStatusCommand>, ChangePlayerStatusCommandHandler>();
        services.AddScoped<ICommandHandler<InsertPlayerStatusPeriodCommand>, InsertPlayerStatusPeriodCommandHandler>();
        services.AddScoped<ICommandHandler<RemovePlayerStatusPeriodCommand>, RemovePlayerStatusPeriodCommandHandler>();

        return services;
    }
}
