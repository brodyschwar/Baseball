using Microsoft.Extensions.DependencyInjection.Extensions;
using SeasonService.Application.Abstractions.Messaging;
using SeasonService.Application.ScheduledGame.CancelGame;
using SeasonService.Application.ScheduledGame.PostponeGame;
using SeasonService.Application.ScheduledGame.RescheduleGame;
using SeasonService.Application.ScheduledGame.ScheduleGame;
using SeasonService.Application.Season.AddTeamToSeason;
using SeasonService.Application.Season.CreateSeason;
using SeasonService.Application.Season.RemoveTeamFromSeason;
using SeasonService.Domain.ValueObjects;

namespace SeasonService.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // Single shared system clock — handlers that need a clock take TimeProvider
        // and tests substitute a FakeTimeProvider.
        services.TryAddSingleton(TimeProvider.System);

        // Season commands
        services.AddScoped<ICommandHandler<CreateSeasonCommand>, CreateSeasonCommandHandler>();
        services.AddScoped<ICommandHandler<AddTeamToSeasonCommand>, AddTeamToSeasonCommandHandler>();
        services.AddScoped<ICommandHandler<RemoveTeamFromSeasonCommand>, RemoveTeamFromSeasonCommandHandler>();

        // ScheduledGame commands
        services.AddScoped<ICommandHandler<ScheduleGameCommand, ScheduledGameId>, ScheduleGameCommandHandler>();
        services.AddScoped<ICommandHandler<RescheduleGameCommand>, RescheduleGameCommandHandler>();
        services.AddScoped<ICommandHandler<CancelGameCommand>, CancelGameCommandHandler>();
        services.AddScoped<ICommandHandler<PostponeGameCommand>, PostponeGameCommandHandler>();

        return services;
    }
}
